using System.Text.Json;
using SocioMobileApp.Models;

namespace SocioMobileApp.Services;

/// <summary>Guarda la sesión del turista en el almacenamiento seguro del dispositivo (Android Keystore).</summary>
public class SesionService
{
    private const string Clave = "dec_sesion";
    private SesionUsuario? _actual;
    private bool _cargada;

    public async Task<SesionUsuario?> ObtenerAsync()
    {
        if (!_cargada)
        {
            _cargada = true;
            try
            {
                var json = await SecureStorage.Default.GetAsync(Clave);
                _actual = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<SesionUsuario>(json);
            }
            catch
            {
                _actual = null; // almacenamiento no disponible o dato antiguo: se vuelve a iniciar sesión
            }
        }
        if (_actual is { Vigente: false }) await CerrarAsync();
        return _actual;
    }

    public async Task GuardarAsync(SesionUsuario sesion)
    {
        _actual = sesion;
        _cargada = true;
        try { await SecureStorage.Default.SetAsync(Clave, JsonSerializer.Serialize(sesion)); }
        catch { /* si el dispositivo no permite guardarla, vale solo mientras la app está abierta */ }
    }

    public Task CerrarAsync()
    {
        _actual = null;
        _cargada = true;
        try { SecureStorage.Default.Remove(Clave); } catch { }
        return Task.CompletedTask;
    }
}
