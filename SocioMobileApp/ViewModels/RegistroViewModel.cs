using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

/// <summary>Registro de turista: los mismos campos y reglas que el registro de la web de Descubre EC.</summary>
public partial class RegistroViewModel(ApiService api) : ObservableObject
{
    [ObservableProperty] private string? nombre;
    [ObservableProperty] private string? apellido;
    [ObservableProperty] private string? documento;
    [ObservableProperty] private string? email;
    [ObservableProperty] private string? telefono;
    [ObservableProperty] private string? password;
    [ObservableProperty] private bool aceptaTerminos;
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool cargando;

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task RegistrarAsync()
    {
        Error = Validar();
        if (Error is not null) return;
        Cargando = true;
        try
        {
            await api.RegistrarAsync(Nombre!.Trim(), Apellido!.Trim(), Documento!.Trim(), Email!.Trim().ToLowerInvariant(),
                Telefono!.Replace(" ", ""), Password!);
            Password = null;
            await Views.Dialogo.AvisarAsync("Cuenta creada", $"¡Bienvenido/a a Descubre EC, {Nombre!.Trim().Split(' ')[0]}! Ya puedes reservar.",
                Views.TipoDialogo.Exito, "Continuar");
            await Shell.Current.GoToAsync("../.."); // vuelve a la pantalla que pidió iniciar sesión
        }
        catch (ApiException e)
        {
            Error = e.Status == 409 ? "Ese correo, cédula o teléfono ya tiene una cuenta. Inicia sesión." : e.Message;
        }
        finally
        {
            Cargando = false;
        }
    }

    private string? Validar()
    {
        if (!Validaciones.Nombre(Nombre)) return "Escribe tus nombres (solo letras).";
        if (!Validaciones.Nombre(Apellido)) return "Escribe tus apellidos (solo letras).";
        if (!Validaciones.Cedula(Documento?.Trim())) return "La cédula no es válida: revisa los 10 dígitos.";
        if (!Validaciones.Correo(Email)) return "Escribe un correo válido.";
        if (!Validaciones.Telefono(Telefono)) return "Escribe un celular 09XXXXXXXX o un fijo 0[2-7]XXXXXXX.";
        if (!Validaciones.Clave(Password)) return "La contraseña necesita 8 caracteres o más, con letras y números.";
        if (!AceptaTerminos) return "Acepta los términos y la política de privacidad para continuar.";
        return null;
    }
}
