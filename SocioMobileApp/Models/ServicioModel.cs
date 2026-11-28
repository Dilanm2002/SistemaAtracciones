using System.Text.Json;
using System.Text.Json.Serialization;

namespace SocioMobileApp.Models;

/// <summary>
/// Atracción tal como la publica el BFF (`GET /bff/v1/atracciones`). No declara propiedades tipadas para los campos
/// del servidor: los captura todos como JsonElement y expone propiedades calculadas que nunca lanzan.
/// </summary>
public class ServicioModel
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Campos { get; set; } = new();

    /// <summary>"" si no viene: nunca un Guid inventado.</summary>
    public string Id => JsonCampos.Texto(Campos, "id", "_id", "atraccion_id", "attraction_id", "uuid") ?? "";

    public string Titulo => JsonCampos.Texto(Campos, "name", "nombre", "titulo", "title") ?? "Servicio sin nombre";

    public string? Descripcion => JsonCampos.Texto(Campos, "short_description", "descripcion_corta", "description", "descripcion");

    public string? DescripcionLarga => JsonCampos.Texto(Campos, "long_description", "descripcion", "description");

    public string? Ciudad =>
        JsonCampos.Texto(JsonCampos.Objeto(Campos, "destination"), "name", "nombre") ?? JsonCampos.Texto(Campos, "ciudad", "city");

    public string? Proveedor =>
        JsonCampos.Texto(JsonCampos.Objeto(Campos, "operator"), "name", "nombre")
        ?? JsonCampos.Texto(JsonCampos.Objeto(Campos, "proveedor"), "nombre", "name")
        ?? JsonCampos.Texto(Campos, "proveedor_nombre", "company");

    /// <summary>Precio de adulto. null = "Precio no disponible" (no se inventa).</summary>
    public double? Precio => Positivo(JsonCampos.Numero(Campos, "price", "precio", "precio_adulto", "precio_base"));

    public double? PrecioNino => Positivo(JsonCampos.Numero(Campos, "child_price", "precio_nino"));

    public double? PrecioTerceraEdad => Positivo(JsonCampos.Numero(Campos, "senior_price", "precio_tercera_edad"));

    public double? PrecioEstudiante => Positivo(JsonCampos.Numero(Campos, "student_price", "precio_estudiante"));

    public string PrecioTexto => Precio is double p ? $"Desde {JsonCampos.Dinero(p)}" : "Precio no disponible";

    public double? DuracionHoras => JsonCampos.Numero(Campos, "duration_hours", "duracion_horas");

    public string? DuracionTexto => DuracionHoras is double h ? (h == 1 ? "1 hora" : $"{h:0.#} horas") : null;

    public string? FotoPrincipal => JsonCampos.PrimeraFoto(Campos, ["photos", "fotos", "imagenes"], ["foto_url", "imagen_url", "image_url", "imagen", "image"]);

    public bool TieneFoto => FotoPrincipal is not null;

    /// <summary>Foto para tarjetas del catálogo (WebP de 480 px).</summary>
    public string? FotoTarjeta => JsonCampos.FotoAncho(FotoPrincipal, 480);

    /// <summary>Foto grande del detalle (WebP de 960 px).</summary>
    public string? FotoGrande => JsonCampos.FotoAncho(FotoPrincipal, 960);

    public string? PuntoEncuentro => JsonCampos.Texto(Campos, "meeting_point", "punto_encuentro");

    public bool TienePuntoEncuentro => !string.IsNullOrWhiteSpace(PuntoEncuentro);

    public bool CancelacionGratuita => JsonCampos.Logico(Campos, "free_cancellation", "cancelacion_gratuita") == true;

    public string Resumen => string.Join(" · ", new[] { Ciudad, DuracionTexto }.Where(s => !string.IsNullOrWhiteSpace(s)));

    public bool TieneCiudad => !string.IsNullOrWhiteSpace(Ciudad);
    public bool TieneDuracion => DuracionTexto is not null;

    /// <summary>Calificación real de las reseñas (`ratings`). Sin reseñas no se muestra ninguna estrella inventada.</summary>
    public double? Calificacion
    {
        get
        {
            var r = JsonCampos.Objeto(Campos, "ratings");
            return JsonCampos.Numero(r, "number_of_reviews") is > 0 ? JsonCampos.Numero(r, "score") : null;
        }
    }

    public int NumeroResenas => (int)(JsonCampos.Numero(JsonCampos.Objeto(Campos, "ratings"), "number_of_reviews") ?? 0);
    public bool TieneResenas => Calificacion is not null;
    public bool SinResenas => !TieneResenas;
    public string CalificacionTexto => Calificacion is double c
        ? $"{c.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} ({NumeroResenas} {(NumeroResenas == 1 ? "reseña" : "reseñas")})"
        : "Sin reseñas";

    /// <summary>Insignia «Nuevo» que publica el propio BFF (`badges: ["new"]`).</summary>
    public bool EsNuevo => Campos.TryGetValue("badges", out var b) && b.ValueKind == JsonValueKind.Array
        && b.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == "new");

    /// <summary>Lo que incluye la experiencia (`includes`), tal como lo publica el operador.</summary>
    public IReadOnlyList<string> Incluye => Campos.TryGetValue("includes", out var i) && i.ValueKind == JsonValueKind.Array
        ? i.EnumerateArray().Select(JsonCampos.Texto).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!).ToList()
        : [];

    public bool TieneIncluye => Incluye.Count > 0;

    public string CancelacionTexto => CancelacionGratuita ? "Cancelación gratis hasta 24 h antes" : "Revisa la política de cancelación";

    private static double? Positivo(double? v) => v is > 0 ? v : null;
}
