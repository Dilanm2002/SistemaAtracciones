using System.Globalization;
using System.Text.Json;

namespace SocioMobileApp.Models;

/// <summary>Lectura tolerante de JSON: nunca lanza. Un campo ausente o con otro tipo devuelve null.</summary>
public static class JsonCampos
{
    /// <summary>Primer valor no vacío entre <paramref name="claves"/>, como texto (acepta números).</summary>
    public static string? Texto(IReadOnlyDictionary<string, JsonElement> campos, params string[] claves)
    {
        foreach (var k in claves)
        {
            if (!campos.TryGetValue(k, out var el)) continue;
            var s = Texto(el);
            if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
        }
        return null;
    }

    public static string? Texto(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString(),
        JsonValueKind.Number => el.GetRawText(),
        _ => null,
    };

    /// <summary>Número desde 45, "45.00", "$1,250.50" u objeto {total|amount|adult|value}. null si no se puede.</summary>
    public static double? Numero(JsonElement el)
    {
        switch (el.ValueKind)
        {
            case JsonValueKind.Number:
                return el.TryGetDouble(out var n) ? n : null;
            case JsonValueKind.String:
                var limpio = new string((el.GetString() ?? "").Where(c => char.IsDigit(c) || c is '.' or '-').ToArray());
                return double.TryParse(limpio, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : null;
            case JsonValueKind.Object:
                foreach (var k in new[] { "total", "amount", "adult", "value", "precio", "price" })
                    if (el.TryGetProperty(k, out var sub) && Numero(sub) is double v) return v;
                return null;
            default:
                return null;
        }
    }

    public static double? Numero(IReadOnlyDictionary<string, JsonElement> campos, params string[] claves)
    {
        foreach (var k in claves)
            if (campos.TryGetValue(k, out var el) && Numero(el) is double v) return v;
        return null;
    }

    public static bool? Logico(IReadOnlyDictionary<string, JsonElement> campos, params string[] claves)
    {
        foreach (var k in claves)
            if (campos.TryGetValue(k, out var el) && el.ValueKind is JsonValueKind.True or JsonValueKind.False)
                return el.GetBoolean();
        return null;
    }

    /// <summary>Subobjeto como diccionario (vacío si no existe o no es un objeto).</summary>
    public static IReadOnlyDictionary<string, JsonElement> Objeto(IReadOnlyDictionary<string, JsonElement> campos, string clave)
    {
        if (campos.TryGetValue(clave, out var el) && el.ValueKind == JsonValueKind.Object)
            return el.EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
        return new Dictionary<string, JsonElement>();
    }

    public static IReadOnlyDictionary<string, JsonElement> Campos(JsonElement el) =>
        el.ValueKind == JsonValueKind.Object
            ? el.EnumerateObject().ToDictionary(p => p.Name, p => p.Value)
            : new Dictionary<string, JsonElement>();

    /// <summary>Primera URL http(s) de una lista de textos, de objetos {url} o de un campo directo.</summary>
    public static string? PrimeraFoto(IReadOnlyDictionary<string, JsonElement> campos, string[] listas, string[] directos)
    {
        foreach (var k in listas)
        {
            if (!campos.TryGetValue(k, out var el) || el.ValueKind != JsonValueKind.Array || el.GetArrayLength() == 0) continue;
            var primera = el[0];
            var url = primera.ValueKind switch
            {
                JsonValueKind.String => primera.GetString(),
                JsonValueKind.Object when primera.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.String => u.GetString(),
                _ => null,
            };
            if (url?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true) return url;
        }
        var directa = Texto(campos, directos);
        return directa?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true ? directa : null;
    }

    /// <summary>Elementos de una respuesta `[...]`, `{data:[...]}`, `{items:[...]}` o `{results:[...]}`.</summary>
    public static IEnumerable<JsonElement> Lista(JsonElement raiz)
    {
        var lista = raiz;
        if (raiz.ValueKind == JsonValueKind.Object)
        {
            foreach (var k in new[] { "data", "items", "results", "content", "slots" })
                if (raiz.TryGetProperty(k, out var sub) && sub.ValueKind == JsonValueKind.Array) { lista = sub; break; }
        }
        if (lista.ValueKind != JsonValueKind.Array) yield break;
        foreach (var item in lista.EnumerateArray())
            if (item.ValueKind == JsonValueKind.Object) yield return item;
    }

    /// <summary>
    /// Variante liviana de una foto del sistema: el endpoint /media/ de la tienda entrega WebP de 480 o 960 px con
    /// `?w=` (la misma optimización MOV-002 de la web): ~13 KB en vez de ~220 KB del JPEG original.
    /// Las URLs externas se dejan tal cual.
    /// </summary>
    public static string? FotoAncho(string? url, int ancho)
    {
        if (string.IsNullOrEmpty(url) || !url.Contains("/media/", StringComparison.Ordinal) || url.Contains("w=", StringComparison.Ordinal))
            return url;
        return url + (url.Contains('?') ? "&" : "?") + $"w={ancho}";
    }

    public static string Dinero(double valor) => $"US$ {valor.ToString("0.00", CultureInfo.InvariantCulture)}";
}
