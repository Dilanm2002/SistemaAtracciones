using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Config;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

/// <summary>
/// Catálogo en vivo: pull-to-refresh y sondeo silencioso cada 12 s. Nunca muestra datos inventados.
/// La búsqueda filtra en el teléfono la lista que ya devolvió la API (no usa rutas nuevas).
/// </summary>
public partial class CatalogoViewModel(ApiService api, SesionService sesion) : ObservableObject
{
    private IDispatcherTimer? _sondeo;
    private bool _enCurso;
    private List<ServicioModel> _todos = [];
    private string? _firma;

    /// <summary>Huella del catálogo recibido (todos sus campos): si no cambia, no se toca la lista en pantalla.</summary>
    private static string Firma(List<ServicioModel> lista) =>
        string.Join("|", lista.Select(s => System.Text.Json.JsonSerializer.Serialize(s.Campos)));

    public ObservableCollection<ServicioModel> Servicios { get; } = new();

    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoCargando))]
    private bool cargando = true;

    public bool NoCargando => !Cargando;
    [ObservableProperty] private bool hayError;
    [ObservableProperty] private string mensajeVacio = "Cargando atracciones…";
    [ObservableProperty] private string saludo = "Descubre el Ecuador";
    [ObservableProperty] private string resultadosTexto = "";
    [ObservableProperty] private string? busqueda;

    // ── Buscador (igual al de la web: destino, fecha y personas) ──

    /// <summary>Destinos sugeridos: las ciudades reales del catálogo, las más frecuentes primero.</summary>
    public ObservableCollection<string> Destinos { get; } = new();

    [ObservableProperty] private DateTime fechaBusqueda = DateTime.Today.AddDays(1);
    public DateTime FechaMinima => DateTime.Today;
    public DateTime FechaMaxima => DateTime.Today.AddDays(365);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PersonasTexto))]
    private int personas = 2;

    public string PersonasTexto => Personas == 1 ? "1 persona" : $"{Personas} personas";

    partial void OnBusquedaChanged(string? value) => Filtrar();

    [RelayCommand]
    private void MasPersonas() { if (Personas < 20) Personas++; }

    [RelayCommand]
    private void MenosPersonas() { if (Personas > 1) Personas--; }

    [RelayCommand]
    private void ElegirDestino(string? destino) => Busqueda = destino;

    [RelayCommand]
    private void Buscar()
    {
        Filtrar();
        // Cierra el teclado al buscar, como el envío del formulario en la web
        Application.Current?.Windows.FirstOrDefault()?.Page?.Unfocus();
    }

    [RelayCommand]
    private async Task RefreshCatalogoAsync()
    {
        try { await CargarAsync(silencioso: false); }
        finally { IsRefreshing = false; }
    }

    [RelayCommand]
    private void LimpiarBusqueda() => Busqueda = null;

    private async Task CargarAsync(bool silencioso)
    {
        if (_enCurso) return; // no solapar peticiones
        _enCurso = true;
        if (!silencioso && _todos.Count == 0) { Cargando = true; HayError = false; MensajeVacio = "Cargando atracciones…"; }
        try
        {
            var nuevos = await api.GetCatalogoAsync();
            HayError = false;
            // El sondeo solo redibuja si algo cambió: así las tarjetas (y sus fotos) no se vuelven a cargar cada 12 s
            var firma = Firma(nuevos);
            if (firma == _firma && Servicios.Count > 0) return;
            _firma = firma;
            _todos = nuevos;
            ActualizarDestinos();
            Filtrar();
        }
        catch (ApiException e)
        {
            // En el sondeo se conserva lo último real; en una carga explícita se informa el error.
            if (!silencioso) { HayError = true; MensajeVacio = $"No se pudo cargar el catálogo. {e.Message}"; }
        }
        finally
        {
            _enCurso = false;
            Cargando = false;
        }
    }

    private void Filtrar()
    {
        var q = Normalizar(Busqueda);
        var lista = q.Length == 0
            ? _todos
            : _todos.Where(s => Normalizar($"{s.Titulo} {s.Ciudad} {s.Proveedor}").Contains(q)).ToList();
        Servicios.Clear();
        foreach (var s in lista) Servicios.Add(s);
        ResultadosTexto = _todos.Count == 0 ? "" : q.Length == 0
            ? $"{_todos.Count} {(_todos.Count == 1 ? "experiencia disponible" : "experiencias disponibles")}"
            : $"{lista.Count} de {_todos.Count} para «{Busqueda!.Trim()}»";
        if (!HayError)
            MensajeVacio = _todos.Count == 0 ? "No hay servicios disponibles en este momento." : "Ninguna atracción coincide con tu búsqueda.";
    }

    private void ActualizarDestinos()
    {
        var ciudades = _todos.Where(s => s.TieneCiudad).GroupBy(s => s.Ciudad!)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).Take(10).ToList();
        if (ciudades.SequenceEqual(Destinos)) return;
        Destinos.Clear();
        foreach (var c in ciudades) Destinos.Add(c);
    }

    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";
        var sinTildes = new StringBuilder();
        foreach (var c in texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sinTildes.Append(c);
        return sinTildes.ToString();
    }

    /// <summary>Se llama desde CatalogoPage.OnAppearing.</summary>
    public async Task IniciarAsync(IDispatcher dispatcher)
    {
        var s = await sesion.ObtenerAsync();
        Saludo = s is null ? "Descubre el Ecuador" : $"Hola, {s.Nombre.Split(' ')[0]}";
        _sondeo ??= dispatcher.CreateTimer();
        _sondeo.Interval = ApiConfig.Sondeo;
        _sondeo.Tick -= OnTick;
        _sondeo.Tick += OnTick;
        _sondeo.Start();
        await CargarAsync(silencioso: _todos.Count > 0);
    }

    /// <summary>Se llama desde CatalogoPage.OnDisappearing: sin esto seguiría llamando a la API.</summary>
    public void Detener() => _sondeo?.Stop();

    private async void OnTick(object? sender, EventArgs e) => await CargarAsync(silencioso: true);

    [RelayCommand]
    private Task VerDetalleAsync(ServicioModel? servicio) =>
        servicio is null ? Task.CompletedTask
            : Shell.Current.GoToAsync("detalle", new Dictionary<string, object>
            {
                ["servicio"] = servicio,
                ["fecha"] = FechaBusqueda,   // el detalle abre en la fecha y con las personas buscadas
                ["personas"] = Personas,
            });

    [RelayCommand]
    private Task IrAMisReservasAsync() => Shell.Current.GoToAsync("misreservas");
}
