using SocioMobileApp.Views;

namespace SocioMobileApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("detalle", typeof(DetallePage));
        Routing.RegisterRoute("voucher", typeof(VoucherQrPage));
        Routing.RegisterRoute("misreservas", typeof(MisReservasPage));
        Routing.RegisterRoute("registro", typeof(RegistroPage));
    }

    /// <summary>Lleva al inicio de sesión (al salir, al vencer la sesión o si se intenta algo que la requiere).</summary>
    public static Task IrAlAccesoAsync() => Current.GoToAsync("//acceso");

    /// <summary>Ya autenticado: al catálogo, sin dejar el login en el historial.</summary>
    public static Task IrAlCatalogoAsync() => Current.GoToAsync("//catalogo");
}
