using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class CatalogoPage : ContentPage
{
    private readonly CatalogoViewModel _vm;
    private readonly MisReservasViewModel _reservas;

    public CatalogoPage(CatalogoViewModel vm, MisReservasViewModel reservas)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _reservas = reservas;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ListaCatalogo.SelectedItem = null; // permite volver a tocar el mismo ítem al regresar del detalle
        await _vm.IniciarAsync(Dispatcher);
        _ = _reservas.PrecargarAsync(); // «Mis Reservas» abre al instante
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.Detener();
    }
}
