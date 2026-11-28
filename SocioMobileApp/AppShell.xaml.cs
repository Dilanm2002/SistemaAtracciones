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
        Routing.RegisterRoute("login", typeof(LoginPage));
        Routing.RegisterRoute("registro", typeof(RegistroPage));
    }
}
