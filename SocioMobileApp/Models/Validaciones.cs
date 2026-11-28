using System.Text.RegularExpressions;

namespace SocioMobileApp.Models;

/// <summary>Las mismas reglas que valida la web (frontend/src/utils/validation.js) y el backend (RegisterDto).</summary>
public static class Validaciones
{
    private static readonly Regex ReNombre = new(@"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ' -]{2,120}$");
    private static readonly Regex ReTelefono = new(@"^(09\d{8}|0[2-7]\d{7})$");
    private static readonly Regex ReCorreo = new(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$");
    private static readonly Regex ReClave = new(@"^(?=.*[A-Za-z])(?=.*\d).{8,72}$");

    public static bool Nombre(string? s) => s is not null && ReNombre.IsMatch(s.Trim());
    public static bool Telefono(string? s) => s is not null && ReTelefono.IsMatch(s.Replace(" ", ""));
    public static bool Correo(string? s) => s is not null && ReCorreo.IsMatch(s.Trim());
    public static bool Clave(string? s) => s is not null && ReClave.IsMatch(s);

    /// <summary>Cédula ecuatoriana: 10 dígitos, provincia 01–24 (o 30), tercer dígito &lt; 6 y dígito verificador (módulo 10).</summary>
    public static bool Cedula(string? c)
    {
        if (c is null || !Regex.IsMatch(c, @"^\d{10}$")) return false;
        var provincia = int.Parse(c[..2]);
        if (!((provincia >= 1 && provincia <= 24) || provincia == 30) || c[2] - '0' > 5) return false;
        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var d = (c[i] - '0') * (i % 2 == 0 ? 2 : 1);
            if (d > 9) d -= 9;
            suma += d;
        }
        return (10 - suma % 10) % 10 == c[9] - '0';
    }
}
