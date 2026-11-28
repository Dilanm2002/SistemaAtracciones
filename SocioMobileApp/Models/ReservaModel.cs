using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using SocioMobileApp.Config;

namespace SocioMobileApp.Models;

/// <summary>Reserva tal como la devuelve el BFF (`reservaAWeb`). Lectura tolerante: ningún campo ausente la rompe.</summary>
public partial class ReservaModel : ObservableObject
{
    public ReservaModel(JsonElement json)
    {
        var c = JsonCampos.Campos(json);
        var atr = JsonCampos.Objeto(c, "attraction");
        Id = JsonCampos.Texto(c, "reservation_id", "id") ?? "";
        Codigo = JsonCampos.Texto(c, "code", "codigo", "reservation_code") ?? Id;
        Fecha = JsonCampos.Texto(c, "date", "fecha") ?? "";
        Hora = JsonCampos.Texto(c, "time", "hora") ?? "";
        Personas = (int)Math.Round(JsonCampos.Numero(c, "ticket_count", "tickets") ?? 0);
        Total = JsonCampos.Numero(c, "total_price", "total");
        Atraccion = JsonCampos.Texto(atr, "name", "nombre") ?? "Atracción";
        Ciudad = JsonCampos.Texto(atr, "city", "ciudad");
        Foto = JsonCampos.Texto(atr, "photo") is string f && f.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? JsonCampos.FotoAncho(f, 480) : null;
        PuntoEncuentro = JsonCampos.Texto(atr, "meeting_point");
        Origen = JsonCampos.Texto(c, "origin", "origen") ?? "WEB";
        PermiteCancelar = JsonCampos.Logico(c, "can_cancel") ?? true;
        Asistio = c.ContainsKey("checked_in_at");
        estado = JsonCampos.Texto(c, "status", "estado") ?? "CONFIRMED";
    }

    public string Id { get; }
    public string Codigo { get; }
    public string Fecha { get; }
    public string Hora { get; }
    public int Personas { get; }
    public double? Total { get; }
    public string Atraccion { get; }
    public string? Ciudad { get; }
    public string? Foto { get; }
    public string? PuntoEncuentro { get; }
    public string Origen { get; }
    public bool PermiteCancelar { get; }
    public bool Asistio { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstadoTexto), nameof(PuedeCancelar), nameof(MotivoSinCancelar), nameof(EstaCancelada),
        nameof(EstadoClave), nameof(TieneMotivoSinCancelar))]
    private string estado;

    public bool TieneFoto => Foto is not null;

    public string TotalTexto => Total is double t ? JsonCampos.Dinero(t) : "Total no disponible";

    public string PersonasTexto => Personas == 1 ? "1 persona" : $"{Personas} personas";

    public string FechaTexto => FechaServicio is DateTimeOffset f
        ? f.ToString("ddd d 'de' MMMM yyyy · HH:mm", new CultureInfo("es-EC"))
        : $"{Fecha} {Hora}".Trim();

    public bool EstaCancelada => Estado is "CANCELLED" or "CANCELADA";

    /// <summary>Clave estable para colorear la etiqueta de estado (confirmada, pendiente, cancelada, asistida).</summary>
    public string EstadoClave => EstaCancelada ? "cancelada"
        : Asistio || Estado is "CONFIRMED_ATTENDED" or "ASISTIDA" ? "asistida"
        : Estado is "PENDING" or "PENDIENTE" ? "pendiente"
        : "confirmada";

    public bool TieneMotivoSinCancelar => !string.IsNullOrEmpty(MotivoSinCancelar);
    public bool TienePuntoEncuentro => !string.IsNullOrWhiteSpace(PuntoEncuentro);
    public string OrigenTexto => EsDeBooking ? "Comprada en Booking" : "Comprada en Descubre EC";

    public bool EsDeBooking => string.Equals(Origen, "BOOKING", StringComparison.OrdinalIgnoreCase);

    public string EstadoTexto => Asistio && !EstaCancelada ? "Asistida" : Estado switch
    {
        "CANCELLED" or "CANCELADA" => "Cancelada",
        "PENDING" or "PENDIENTE" => "Pendiente de pago",
        "CONFIRMED" or "CONFIRMADA" => "Confirmada",
        "CONFIRMED_ATTENDED" or "ASISTIDA" => "Asistida",
        _ => Estado,
    };

    /// <summary>Fecha y hora de la salida, en hora de Ecuador. null si el servidor no la envía bien.</summary>
    public DateTimeOffset? FechaServicio
    {
        get
        {
            if (!DateTime.TryParseExact($"{Fecha} {Hora}", ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss"],
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
                return null;
            return new DateTimeOffset(local, ApiConfig.ZonaEcuador);
        }
    }

    /// <summary>
    /// Refleja la regla del backend (cancelación con 24 h o más) para no ofrecer un botón que fallará.
    /// El backend tiene la última palabra: si rechaza, la app muestra su mensaje.
    /// </summary>
    public bool PuedeCancelar =>
        !EstaCancelada && !Asistio && !EsDeBooking && PermiteCancelar
        && FechaServicio is DateTimeOffset f
        && (f - DateTimeOffset.UtcNow).TotalHours >= ApiConfig.HorasMinimasCancelacion;

    public string? MotivoSinCancelar
    {
        get
        {
            if (EstaCancelada || Asistio || PuedeCancelar) return null;
            if (EsDeBooking) return "Comprada en Booking: se cancela desde Booking.";
            if (FechaServicio is DateTimeOffset f && f < DateTimeOffset.UtcNow) return null;
            return $"Ya no se puede cancelar: faltan menos de {ApiConfig.HorasMinimasCancelacion} h.";
        }
    }
}
