using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Config;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

/// <summary>Historial del turista (web y Booking) con cancelación según la regla de 24 h.</summary>
public partial class MisReservasViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    private IDispatcherTimer? _sondeo;
    private bool _enCurso;

    /// <summary>Sube al cancelar o refrescar: una respuesta de sondeo iniciada antes se descarta (anti-rebote).</summary>
    private int _epoca;

    public ObservableCollection<ReservaModel> Reservas { get; } = new();

    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool cargando = true;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneSesion))]
    private bool requiereSesion;

    public bool TieneSesion => !RequiereSesion;
    [ObservableProperty] private string mensajeVacio = "Cargando…";
    [ObservableProperty] private string? nombreUsuario;
    [ObservableProperty] private string? rolTexto;
    [ObservableProperty] private bool esPersonal;

    public async Task IniciarAsync(IDispatcher dispatcher)
    {
        var s = await sesion.ObtenerAsync();
        RequiereSesion = s is null;
        NombreUsuario = s?.Nombre;
        RolTexto = s is null ? null : $"{s.RolTexto} · {s.Email}";
        EsPersonal = s?.EsPersonal == true;
        if (s is null)
        {
            Reservas.Clear();
            Cargando = false;
            MensajeVacio = "Inicia sesión para ver tus reservas.";
            return;
        }
        _sondeo ??= dispatcher.CreateTimer();
        _sondeo.Interval = ApiConfig.Sondeo;
        _sondeo.Tick -= OnTick;
        _sondeo.Tick += OnTick;
        _sondeo.Start();
        await CargarAsync(silencioso: Reservas.Count > 0);
    }

    public void Detener() => _sondeo?.Stop();

    private async void OnTick(object? sender, EventArgs e) => await CargarAsync(silencioso: true);

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            _epoca++;
            await CargarAsync(silencioso: false, forzar: true);
        }
        finally { IsRefreshing = false; }
    }

    private async Task CargarAsync(bool silencioso, bool forzar = false)
    {
        if (_enCurso && !forzar) return;
        _enCurso = true;
        var epoca = _epoca;
        try
        {
            var lista = await api.GetMisReservasAsync();
            if (epoca != _epoca) return; // una acción más nueva (cancelar/refrescar) ya actualizó la lista
            Reservas.Clear();
            foreach (var r in lista.OrderByDescending(r => r.FechaServicio ?? DateTimeOffset.MinValue)) Reservas.Add(r);
            MensajeVacio = "Todavía no tienes reservas.";
        }
        catch (ApiException e) when (e.SinSesion)
        {
            Detener();
            RequiereSesion = true;
            Reservas.Clear();
            MensajeVacio = "Tu sesión venció. Inicia sesión de nuevo.";
        }
        catch (ApiException e)
        {
            if (!silencioso) MensajeVacio = $"No se pudieron cargar tus reservas. {e.Message}";
        }
        finally
        {
            _enCurso = false;
            Cargando = false;
        }
    }

    [RelayCommand]
    private Task IniciarSesionAsync() => Shell.Current.GoToAsync("login");

    [RelayCommand]
    private Task ExplorarAsync() => Shell.Current.GoToAsync("//catalogo");

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        Detener();
        await sesion.CerrarAsync();
        Reservas.Clear();
        RequiereSesion = true;
        NombreUsuario = null;
        RolTexto = null;
        EsPersonal = false;
        MensajeVacio = "Inicia sesión para ver tus reservas.";
    }

    [RelayCommand]
    private Task VerVoucherAsync(ReservaModel? r) =>
        r is null ? Task.CompletedTask : Shell.Current.GoToAsync("voucher", new Dictionary<string, object> { ["reserva"] = r });

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task CancelarAsync(ReservaModel? r)
    {
        if (r is null || !r.PuedeCancelar) return;
        var ok = await Shell.Current.DisplayAlertAsync("Cancelar reserva",
            $"¿Cancelar {r.Codigo} ({r.Atraccion}, {r.FechaTexto})? Con 24 h o más de anticipación se reembolsa el 100 %.",
            "Sí, cancelar", "No");
        if (!ok) return;

        _epoca++; // descarta cualquier sondeo en vuelo que pudiera volver a pintar CONFIRMED
        try
        {
            var actualizada = await api.CancelarReservaAsync(r.Id, "Cancelada por el turista desde la app móvil", Guid.NewGuid().ToString());
            r.Estado = actualizada.EstaCancelada ? actualizada.Estado : "CANCELLED";
            await Shell.Current.DisplayAlertAsync("Reserva cancelada", $"La reserva {r.Codigo} quedó cancelada.", "Aceptar");
        }
        catch (ApiException e)
        {
            await Shell.Current.DisplayAlertAsync("No se pudo cancelar", e.Message, "Aceptar");
        }
        _epoca++;
        await CargarAsync(silencioso: false, forzar: true); // muestra lo que el servidor registró
    }
}
