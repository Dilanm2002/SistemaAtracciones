using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

/// <summary>Inicio de sesión del turista con la cuenta de la web de Descubre EC.</summary>
public partial class LoginViewModel(ApiService api) : ObservableObject
{
    [ObservableProperty] private string? email;
    [ObservableProperty] private string? password;
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool cargando;

    [RelayCommand]
    private Task IrARegistroAsync() => Shell.Current.GoToAsync("registro");

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task IniciarSesionAsync()
    {
        Error = null;
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            Error = "Escribe tu correo y tu contraseña.";
            return;
        }
        Cargando = true;
        try
        {
            await api.IniciarSesionAsync(Email.Trim(), Password);
            Password = null;
            await AppShell.IrAlCatalogoAsync(); // ya autenticado: al catálogo (el login no queda en el historial)
        }
        catch (ApiException e)
        {
            Error = e.Status == 401 ? "Correo o contraseña incorrectos." : e.Message;
        }
        finally
        {
            Cargando = false;
        }
    }
}
