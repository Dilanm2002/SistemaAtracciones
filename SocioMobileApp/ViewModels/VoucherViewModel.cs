using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QRCoder;
using SocioMobileApp.Models;

namespace SocioMobileApp.ViewModels;

/// <summary>
/// Voucher de check-in: el QR lleva el código real que devolvió el backend (DEC-XXXXXX).
/// Recién reservada, la pantalla es el momento cumbre del flujo: confirma el éxito y ofrece el siguiente paso.
/// </summary>
public partial class VoucherViewModel : ObservableObject, IQueryAttributable
{
    [ObservableProperty] private ReservaModel? reserva;
    [ObservableProperty] private ImageSource? qr;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Encabezado), nameof(Subencabezado))]
    private bool nueva;

    private bool Pendiente => Reserva?.EstadoClave == "pendiente";

    public string Encabezado => !Nueva ? "Tu voucher" : Pendiente ? "¡Reserva registrada!" : "¡Reserva confirmada!";

    public string Subencabezado => !Nueva
        ? "Muéstralo en el punto de encuentro junto con tu cédula."
        : Pendiente
            ? "Tus cupos están apartados. El operador confirmará tu pago; guarda este código."
            : "Guarda este código. Lo encuentras también en «Mis Reservas».";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("reserva", out var r) || r is not ReservaModel reserva) return;
        Reserva = reserva;
        Nueva = query.TryGetValue("nueva", out var n) && n is true;
        Qr = GenerarQr(reserva.Codigo);
    }

    public static ImageSource GenerarQr(string codigoReserva)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode($"BOOKING-RESERVA:{codigoReserva}", QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(datos).GetGraphic(20);
        return ImageSource.FromStream(() => new MemoryStream(png));
    }

    [RelayCommand]
    private Task IrAMisReservasAsync() => Shell.Current.GoToAsync("//catalogo/misreservas");

    [RelayCommand]
    private Task IrAlCatalogoAsync() => Shell.Current.GoToAsync("//catalogo");
}
