using CommunityToolkit.Mvvm.ComponentModel;

namespace SocioMobileApp.Models;

/// <summary>Contador de entradas de una categoría de edad. Solo existen las que la API publica con precio.</summary>
public partial class TicketCategoria : ObservableObject
{
    /// <summary>Clave del cuerpo de la reserva en el BFF: adults, children, seniors o students.</summary>
    public required string Clave { get; init; }
    public required string Nombre { get; init; }
    public required double Precio { get; init; }
    public int Minimo { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtotal))]
    private int cantidad;

    /// <summary>Texto bajo el nombre (p. ej. «0–4 años · ocupan cupo» en infantes).</summary>
    public string? Nota { get; init; }

    public string PrecioTexto => Precio <= 0 ? (Nota is null ? "Gratis" : $"Gratis · {Nota}") : JsonCampos.Dinero(Precio);
    public double Subtotal => Cantidad * Precio;
}
