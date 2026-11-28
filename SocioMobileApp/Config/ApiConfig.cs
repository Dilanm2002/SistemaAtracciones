namespace SocioMobileApp.Config;

/// <summary>
/// URLs vigentes de la API ya desplegada. ÚNICO lugar donde se configuran (si el gateway cambia de URL, se edita aquí).
/// La app usa las mismas rutas que la web de Descubre EC (BFF), como turista con sesión; nunca las rutas /api/v3
/// de Booking, porque exigen la X-API-Key del socio y esa llave no puede viajar dentro de un APK.
/// </summary>
public static class ApiConfig
{
    /// <summary>BFF de la web detrás del API Gateway en Azure Container Apps (termina en "/").</summary>
    public const string BffUrl = "https://descubre-gateway.lemonrock-d96f5081.chilecentral.azurecontainerapps.io/bff/v1/";

    /// <summary>Inicio de sesión de turistas (API de la tienda en Vercel). Emite el JWT que acepta el BFF.</summary>
    public const string AuthUrl = "https://sistemaatracciones-backend.vercel.app/api/v1/";

    public static readonly TimeSpan TimeoutLectura = TimeSpan.FromSeconds(20);

    /// <summary>Reservas y cancelaciones (la saga recorre 7 microservicios).</summary>
    public static readonly TimeSpan TimeoutReserva = TimeSpan.FromSeconds(45);

    /// <summary>Sondeo silencioso del catálogo y de "Mis reservas".</summary>
    public static readonly TimeSpan Sondeo = TimeSpan.FromSeconds(12);

    /// <summary>Refresco de los turnos mientras el detalle está abierto.</summary>
    public static readonly TimeSpan SondeoTurnos = TimeSpan.FromSeconds(10);

    /// <summary>Misma ventana que el backend (versión 3.0.0): cancelación con 24 h o más de anticipación.</summary>
    public const int HorasMinimasCancelacion = 24;

    /// <summary>Las fechas y horas de las salidas están en hora de Ecuador continental (UTC-5).</summary>
    public static readonly TimeSpan ZonaEcuador = TimeSpan.FromHours(-5);
}
