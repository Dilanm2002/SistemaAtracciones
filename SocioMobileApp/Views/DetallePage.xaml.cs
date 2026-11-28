using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class DetallePage : ContentPage
{
    private readonly DetalleViewModel _vm;

    public DetallePage(DetalleViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.IniciarAsync(Dispatcher); // también al volver del inicio de sesión
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.Detener();
    }
}
