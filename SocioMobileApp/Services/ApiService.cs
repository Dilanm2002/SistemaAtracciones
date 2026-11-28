using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SocioMobileApp.Config;
using SocioMobileApp.Models;

namespace SocioMobileApp.Services;

public class ApiException(int status, string mensaje) : Exception(mensaje)
{
    public int Status { get; } = status;
    public bool SinSesion => Status == (int)HttpStatusCode.Unauthorized;
}

/// <summary>
/// Cliente HTTP de la API ya desplegada. Solo consume rutas existentes del BFF (ver docs del README de la app).
/// Las cabeceras variables van en cada HttpRequestMessage (nunca en DefaultRequestHeaders).
/// </summary>
public class ApiService(SesionService sesion)
{
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };

    private async Task<JsonElement> EnviarAsync(HttpMethod metodo, string url, object? cuerpo, string? idempotencyKey,
        TimeSpan timeout, bool conSesion)
    {
        using var req = new HttpRequestMessage(metodo, url);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Headers.Add("X-Correlation-Id", Guid.NewGuid().ToString());
        if (idempotencyKey is not null) req.Headers.Add("Idempotency-Key", idempotencyKey);
        if (conSesion)
        {
            var s = await sesion.ObtenerAsync() ?? throw new ApiException(401, "Inicia sesión para continuar.");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Token);
        }
        if (cuerpo is not null)
            req.Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

        using var cts = new CancellationTokenSource(timeout);
        HttpResponseMessage res;
        try
        {
            res = await _http.SendAsync(req, cts.Token);
        }
        catch (OperationCanceledException)
        {
            throw new ApiException(0, "El servidor tardó demasiado en responder.");
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, "No se pudo conectar con el servidor. Revisa tu conexión.");
        }

        using (res)
        {
            var texto = await res.Content.ReadAsStringAsync();
            JsonElement json = default;
            try { if (!string.IsNullOrWhiteSpace(texto)) json = JsonDocument.Parse(texto).RootElement.Clone(); } catch (JsonException) { }

            if (res.IsSuccessStatusCode) return json;
            if (res.StatusCode == HttpStatusCode.Unauthorized && conSesion) await sesion.CerrarAsync();

            // ProblemDetails RFC 7807: { title, detail, status }; los servicios NestJS usan también "message"
            var mensaje = $"Error del servidor (HTTP {(int)res.StatusCode}).";
            if (json.ValueKind == JsonValueKind.Object)
                foreach (var k in new[] { "detail", "message", "title" })
                    if (json.TryGetProperty(k, out var m) && m.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(m.GetString()))
                    { mensaje = m.GetString()!; break; }
            throw new ApiException((int)res.StatusCode, mensaje);
        }
    }

    private static string Bff(string ruta) => ApiConfig.BffUrl + ruta;

    // ── Sesión ──

    /// <summary>`POST /api/v1/auth/login` de la tienda. Sin cabecera DPoP el token es Bearer (lo acepta el BFF).</summary>
    public async Task<SesionUsuario> IniciarSesionAsync(string email, string password)
    {
        var r = await EnviarAsync(HttpMethod.Post, ApiConfig.AuthUrl + "auth/login", new { email, password }, null,
            ApiConfig.TimeoutLectura, conSesion: false);
        return await AbrirSesionAsync(r, email);
    }

    /// <summary>
    /// `POST /api/v1/auth/register` de la tienda (los mismos campos que el registro de la web). Devuelve la sesión
    /// igual que el login.
    /// </summary>
    public async Task<SesionUsuario> RegistrarAsync(string nombre, string apellido, string documento, string email, string telefono, string password)
    {
        var r = await EnviarAsync(HttpMethod.Post, ApiConfig.AuthUrl + "auth/register",
            new { nombre, apellido, documento, email, telefono, password }, null, ApiConfig.TimeoutLectura, conSesion: false);
        return await AbrirSesionAsync(r, email);
    }

    private async Task<SesionUsuario> AbrirSesionAsync(JsonElement r, string email)
    {
        var c = JsonCampos.Campos(r);
        var token = JsonCampos.Texto(c, "access_token", "token")
            ?? throw new ApiException(0, "El servidor no devolvió un token de sesión.");
        var vence = DateTimeOffset.TryParse(JsonCampos.Texto(c, "expires_at"), out var v) ? v : DateTimeOffset.UtcNow.AddHours(1);
        var u = JsonCampos.Objeto(c, "user");
        var nueva = new SesionUsuario(token, vence,
            JsonCampos.Texto(u, "nombre", "name") ?? email,
            JsonCampos.Texto(u, "email") ?? email,
            JsonCampos.Texto(u, "telefono", "phone"),
            JsonCampos.Texto(u, "documento", "document"),
            JsonCampos.Texto(u, "rol") ?? "CLIENTE");
        await sesion.GuardarAsync(nueva);

        // Igual que la web: la cuenta de cliente queda también en ms-identity, para que Booking la reconozca por
        // cédula o correo. Si falla no afecta a la sesión.
        if (!nueva.EsPersonal)
            _ = SincronizarTuristaAsync(JsonCampos.Texto(u, "nombres"), JsonCampos.Texto(u, "apellidos"), nueva.Documento, nueva.Telefono);
        return nueva;
    }

    /// <summary>`PUT /bff/v1/turistas/mi-cuenta` (la misma llamada que hace la web al iniciar sesión).</summary>
    private async Task SincronizarTuristaAsync(string? nombres, string? apellidos, string? documento, string? telefono)
    {
        if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos)) return;
        try
        {
            await EnviarAsync(HttpMethod.Put, Bff("turistas/mi-cuenta"), new { nombres, apellidos, documento, telefono }, null,
                ApiConfig.TimeoutLectura, conSesion: true);
        }
        catch (ApiException) { /* opcional: la reserva igual funciona con el correo de la sesión */ }
    }

    // ── Catálogo (público) ──

    /// <summary>`GET /bff/v1/atracciones` → `{ data: [...] }`. Un ítem malformado se omite; la lista nunca es inventada.</summary>
    public async Task<List<ServicioModel>> GetCatalogoAsync()
    {
        var raiz = await EnviarAsync(HttpMethod.Get, Bff("atracciones?limit=100"), null, null, ApiConfig.TimeoutLectura, false);
        var items = new List<ServicioModel>();
        foreach (var el in JsonCampos.Lista(raiz))
        {
            try { if (el.Deserialize<ServicioModel>() is { } s && s.Id != "") items.Add(s); }
            catch (JsonException) { }
        }
        return items;
    }

    /// <summary>`GET /bff/v1/atracciones/{id}`.</summary>
    public async Task<ServicioModel> GetDetalleAsync(string id)
    {
        var raiz = await EnviarAsync(HttpMethod.Get, Bff($"atracciones/{Uri.EscapeDataString(id)}"), null, null, ApiConfig.TimeoutLectura, false);
        return raiz.Deserialize<ServicioModel>() ?? throw new ApiException(0, "La atracción no se pudo leer.");
    }

    /// <summary>`GET /bff/v1/atracciones/{id}/availability?date=AAAA-MM-DD` → `{ slots: [{ time, capacity, available }], unavailable_reason? }`.</summary>
    public async Task<(List<TurnoModel> Turnos, string? Motivo)> GetTurnosAsync(string id, DateTime fecha)
    {
        var raiz = await EnviarAsync(HttpMethod.Get,
            Bff($"atracciones/{Uri.EscapeDataString(id)}/availability?date={fecha:yyyy-MM-dd}"), null, null, ApiConfig.TimeoutLectura, false);
        var turnos = new List<TurnoModel>();
        foreach (var el in JsonCampos.Lista(raiz))
        {
            var c = JsonCampos.Campos(el);
            if (JsonCampos.Texto(c, "time", "hora") is not string hora) continue;
            turnos.Add(new TurnoModel
            {
                Hora = hora.Length > 5 ? hora[..5] : hora,
                Capacidad = (int)Math.Round(JsonCampos.Numero(c, "capacity", "capacidad") ?? 0),
                Disponibles = (int)Math.Round(JsonCampos.Numero(c, "available", "disponibles", "available_spots") ?? 0),
            });
        }
        var motivo = raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty("unavailable_reason", out var m) ? JsonCampos.Texto(m) : null;
        return (turnos, motivo);
    }

    // ── Reservas del turista (con sesión) ──

    /// <summary>
    /// `POST /bff/v1/atracciones/{id}/reservations` con Idempotency-Key. Reserva atómica e individual (sin carrito):
    /// el BFF la pasa a ms-booking, que orquesta la saga.
    /// </summary>
    public async Task<ReservaModel> CrearReservaAsync(string atraccionId, object payload, string idempotencyKey)
    {
        var r = await EnviarAsync(HttpMethod.Post, Bff($"atracciones/{Uri.EscapeDataString(atraccionId)}/reservations"),
            payload, idempotencyKey, ApiConfig.TimeoutReserva, true);
        return new ReservaModel(r);
    }

    /// <summary>`GET /bff/v1/atracciones/reservations` → lista de las reservas del turista (web y Booking).</summary>
    public async Task<List<ReservaModel>> GetMisReservasAsync()
    {
        var raiz = await EnviarAsync(HttpMethod.Get, Bff("atracciones/reservations"), null, null, ApiConfig.TimeoutLectura, true);
        return JsonCampos.Lista(raiz).Select(el => new ReservaModel(el)).Where(r => r.Id != "").ToList();
    }

    /// <summary>`POST /bff/v1/atracciones/reservations/{id}/cancel` { reason }. El backend aplica la regla de 24 h.</summary>
    public async Task<ReservaModel> CancelarReservaAsync(string reservaId, string motivo, string idempotencyKey)
    {
        var r = await EnviarAsync(HttpMethod.Post, Bff($"atracciones/reservations/{Uri.EscapeDataString(reservaId)}/cancel"),
            new { reason = motivo }, idempotencyKey, ApiConfig.TimeoutReserva, true);
        return new ReservaModel(r);
    }
}
