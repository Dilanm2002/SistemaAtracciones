namespace SocioMobileApp.Models;

/// <summary>
/// Sesión de quien inició sesión: el JWT que emite el login y los datos del perfil para precargar la reserva.
/// Roles del sistema: CLIENTE (turista), OPERADOR (empresa) y ADMIN. La app es solo para el turista (guía RDA3):
/// el personal puede entrar y reservar como cliente, pero su gestión (panel) sigue en la web.
/// </summary>
public sealed record SesionUsuario(
    string Token,
    DateTimeOffset Vence,
    string Nombre,
    string Email,
    string? Telefono,
    string? Documento,
    string Rol = "CLIENTE")
{
    public bool Vigente => Vence > DateTimeOffset.UtcNow.AddMinutes(1);

    public bool EsPersonal => Rol is "ADMIN" or "OPERADOR";

    public string RolTexto => Rol switch
    {
        "ADMIN" => "Administrador",
        "OPERADOR" => "Operador",
        _ => "Turista",
    };
}
