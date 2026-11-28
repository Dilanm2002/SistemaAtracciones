using System.ComponentModel;
using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class MisReservasPage : ContentPage
{
    private readonly MisReservasViewModel _vm;

    public MisReservasPage(MisReservasViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.PropertyChanged += AlCambiar;
    }

    /// <summary>«Salir» solo aparece con sesión iniciada (los ToolbarItem no tienen IsVisible).</summary>
    private void AlCambiar(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MisReservasViewModel.TieneSesion)) return;
        if (_vm.TieneSesion && !ToolbarItems.Contains(BotonSalir)) ToolbarItems.Add(BotonSalir);
        if (!_vm.TieneSesion) ToolbarItems.Remove(BotonSalir);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.IniciarAsync(Dispatcher); // también al volver del inicio de sesión
        AlCambiar(this, new PropertyChangedEventArgs(nameof(MisReservasViewModel.TieneSesion)));
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.Detener();
    }
}
