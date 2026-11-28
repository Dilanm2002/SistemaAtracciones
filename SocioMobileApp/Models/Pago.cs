using CommunityToolkit.Mvvm.ComponentModel;

namespace SocioMobileApp.Models;

/// <summary>Las mismas formas de pago del checkout de la web (Checkout.jsx): tarjeta, transferencia y en sitio.</summary>
public partial class MetodoPago : ObservableObject
{
    public required string Clave { get; init; }        // TARJETA, TRANSFERENCIA o EN_SITIO (los que acepta el BFF)
    public required string Nombre { get; init; }
    public required string Descripcion { get; init; }
    public required string Icono { get; init; }

    [ObservableProperty] private bool seleccionado;

    public override string ToString() => Nombre;

    public static IReadOnlyList<MetodoPago> Todos() =>
    [
        new() { Clave = "TARJETA", Nombre = "Tarjeta de crédito o débito", Descripcion = "Confirmación inmediata", Icono = "ic_tarjeta.png" },
        new() { Clave = "TRANSFERENCIA", Nombre = "Transferencia bancaria", Descripcion = "Tu reserva queda pendiente hasta verificar el pago (máx. 24 h)", Icono = "ic_banco.png" },
        new() { Clave = "EN_SITIO", Nombre = "Pago en el punto de encuentro", Descripcion = "Efectivo el día del tour. Reserva pendiente de confirmación del operador", Icono = "ic_efectivo.png" },
    ];
}

/// <summary>
/// Validación de tarjeta igual a la web (pago simulado del prototipo): Luhn, vencimiento MM/AA, CVV y titular.
/// Nunca se envía el número completo ni el CVV (PCI-DSS): solo marca, 4 últimos dígitos, titular y vencimiento.
/// </summary>
public static class Tarjeta
{
    public static string Digitos(string? numero) => new((numero ?? "").Where(char.IsDigit).ToArray());

    public static bool Luhn(string? numero)
    {
        var d = Digitos(numero);
        if (d.Length < 13 || d.Length > 19) return false;
        var suma = 0;
        for (var i = 0; i < d.Length; i++)
        {
            var n = d[d.Length - 1 - i] - '0';
            if (i % 2 == 1) { n *= 2; if (n > 9) n -= 9; }
            suma += n;
        }
        return suma % 10 == 0;
    }

    /// <summary>Marca por el prefijo (IIN), como marcaTarjeta() de la web.</summary>
    public static string Marca(string? numero)
    {
        var d = Digitos(numero);
        if (d.StartsWith('4')) return "VISA";
        if (d.Length >= 2 && (d[..2] is "51" or "52" or "53" or "54" or "55" || d[..2] is "22" or "23" or "24" or "25" or "26" or "27")) return "MASTERCARD";
        if (d.StartsWith("34") || d.StartsWith("37")) return "AMEX";
        if (d.StartsWith("36") || d.StartsWith("38") || (d.Length >= 3 && d[..3] is "300" or "301" or "302" or "303" or "304" or "305")) return "DINERS";
        return "OTRA";
    }

    public static string NombreMarca(string marca) => marca switch
    {
        "VISA" => "VISA",
        "MASTERCARD" => "Mastercard",
        "AMEX" => "American Express",
        "DINERS" => "Diners Club",
        _ => "",
    };

    /// <summary>"4111111111111111" → "4111 1111 1111 1111" (máx. 16 dígitos, como fmtCard de la web).</summary>
    public static string Formatear(string? numero)
    {
        var d = Digitos(numero);
        if (d.Length > 16) d = d[..16];
        return string.Join(" ", Enumerable.Range(0, (d.Length + 3) / 4).Select(i => d.Substring(i * 4, Math.Min(4, d.Length - i * 4))));
    }

    /// <summary>Vista previa: dígitos escritos y el resto como puntos, en grupos de 4.</summary>
    public static string Visible(string? numero)
    {
        var d = Digitos(numero);
        var s = string.Concat(Enumerable.Range(0, 16).Select(i => i < d.Length ? d[i] : '•'));
        return string.Join(" ", Enumerable.Range(0, 4).Select(i => s.Substring(i * 4, 4)));
    }

    /// <summary>"1228" → "12/28" (como fmtExp de la web).</summary>
    public static string FormatearVence(string? v)
    {
        var d = Digitos(v);
        if (d.Length > 4) d = d[..4];
        return d.Length > 2 ? $"{d[..2]}/{d[2..]}" : d;
    }

    /// <summary>null si es válida; si no, el mensaje de la web.</summary>
    public static string? ValidarVence(string? exp)
    {
        var partes = (exp ?? "").Split('/');
        if (partes.Length != 2 || !int.TryParse(partes[0], out var mm) || !int.TryParse(partes[1], out var yy) || mm is < 1 or > 12)
            return "Fecha inválida o tarjeta vencida (MM/AA).";
        var ahora = DateTime.Now;
        if (new DateTime(2000 + yy, mm, 1).AddMonths(1) <= ahora) return "Fecha inválida o tarjeta vencida (MM/AA).";
        if (2000 + yy > ahora.Year + 20) return "El año de vencimiento no es válido.";
        return null;
    }
}
