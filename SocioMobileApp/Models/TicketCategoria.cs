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

    public string PrecioTexto => JsonCampos.Dinero(Precio);
    public double Subtotal => Cantidad * Precio;
}
