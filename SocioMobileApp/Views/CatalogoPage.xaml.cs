using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class CatalogoPage : ContentPage
{
    private readonly CatalogoViewModel _vm;

    public CatalogoPage(CatalogoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ListaCatalogo.SelectedItem = null; // permite volver a tocar el mismo ítem al regresar del detalle
        await _vm.IniciarAsync(Dispatcher);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.Detener();
    }
}
