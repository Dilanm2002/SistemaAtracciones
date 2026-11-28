using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SocioMobileApp.Config;
using SocioMobileApp.Models;
using SocioMobileApp.Services;

namespace SocioMobileApp.ViewModels;

public record MetodoPago(string Clave, string Nombre)
{
    public override string ToString() => Nombre;
}

/// <summary>
/// Detalle y reserva de una atracción: fecha → turnos con aforo → entradas por edad → datos del titular → Reservar.
/// Una sola reserva atómica por intento, con su Idempotency-Key (se reutiliza en los reintentos).
/// </summary>
public partial class DetalleViewModel : ObservableObject, IQueryAttributable
{
    private static readonly Regex ReTelefono = new(@"^(09\d{8}|0[2-7]\d{7}|\+[1-9]\d{7,14})$");
    private static readonly Regex ReNombre = new(@"^\S+(\s+\S+)+$");

    private readonly ApiService _api;
    private readonly SesionService _sesion;
    private IDispatcherTimer? _sondeo;
    private int _epocaTurnos;

    /// <summary>Identifica la intención de compra; cambia solo tras el éxito o si cambian los datos de la reserva.</summary>
    private string _idempotencyKey = Guid.NewGuid().ToString();

    public DetalleViewModel(ApiService api, SesionService sesion)
    {
        _api = api;
        _sesion = sesion;
        Categorias.CollectionChanged += (_, _) => ActualizarTotal();
    }

    public ObservableCollection<TurnoModel> Turnos { get; } = new();
    public ObservableCollection<TicketCategoria> Categorias { get; } = new();

    /// <summary>Solo métodos sin datos de tarjeta: la app nunca maneja números de tarjeta.</summary>
    public IReadOnlyList<MetodoPago> MetodosPago { get; } =
        [new("EN_SITIO", "Pago en el punto de encuentro"), new("TRANSFERENCIA", "Transferencia bancaria")];

    [ObservableProperty] private ServicioModel? servicio;
    [ObservableProperty] private DateTime fechaMinima = DateTime.Today;
    /// <summary>Empieza en mañana: a la hora en que se abre la app, hoy suele no tener salidas pendientes.</summary>
    [ObservableProperty] private DateTime? fecha = DateTime.Today.AddDays(1);
    [ObservableProperty] private bool cargandoTurnos;
    [ObservableProperty] private string? mensajeTurnos;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ResumenSeleccion))]
    private TurnoModel? turnoSeleccionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ResumenSeleccion))]
    private string totalTexto = JsonCampos.Dinero(0);

    [ObservableProperty] private bool hayTurnos;
    [ObservableProperty] private string? avisoPersonal;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinSesion))]
    private bool haySesion;
    [ObservableProperty] private string? nombre;
    [ObservableProperty] private string? telefono;
    [ObservableProperty] private string? documento;
    [ObservableProperty] private string? email;
    [ObservableProperty] private MetodoPago? metodoPago;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneError))]
    private string? error;

    public bool TieneError => !string.IsNullOrEmpty(Error);
    [ObservableProperty] private bool enviando;

    public bool TienePrecio => Servicio?.Precio is not null;
    public bool SinPrecio => !TienePrecio;
    public bool SinSesion => !HaySesion;
    public bool TieneAvisoPersonal => !string.IsNullOrEmpty(AvisoPersonal);

    /// <summary>Lo que se está por reservar, siempre visible en la barra inferior.</summary>
    public string ResumenSeleccion
    {
        get
        {
            var personas = TotalPersonas == 1 ? "1 persona" : $"{TotalPersonas} personas";
            if (TurnoSeleccionado is null || Fecha is not DateTime d) return $"{personas} · elige un turno";
            return $"{d.ToString("ddd d MMM", new System.Globalization.CultureInfo("es-EC"))} · {TurnoSeleccionado.Hora} · {personas}";
        }
    }

    partial void OnAvisoPersonalChanged(string? value) => OnPropertyChanged(nameof(TieneAvisoPersonal));

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("servicio", out var s) && s is ServicioModel servicio && !ReferenceEquals(servicio, Servicio))
        {
            Servicio = servicio;
            OnPropertyChanged(nameof(TienePrecio));
            OnPropertyChanged(nameof(SinPrecio));
            ArmarCategorias(servicio);
            // Lo que se buscó en el catálogo: fecha y personas (como el buscador de la web)
            if (query.TryGetValue("personas", out var p) && p is int personas && Categorias.FirstOrDefault(c => c.Clave == "adults") is { } adultos)
                adultos.Cantidad = Math.Max(1, personas);
            if (query.TryGetValue("fecha", out var f) && f is DateTime fecha && fecha.Date >= DateTime.Today)
                Fecha = fecha.Date;
        }
    }

    private void ArmarCategorias(ServicioModel s)
    {
        foreach (var c in Categorias) c.PropertyChanged -= OnCantidadCambio;
        Categorias.Clear();
        if (s.Precio is not double adulto) return; // sin precio no se vende (no se inventa)
        var lista = new List<TicketCategoria> { new() { Clave = "adults", Nombre = "Adultos", Precio = adulto, Minimo = 1, Cantidad = 1 } };
        if (s.PrecioNino is double n) lista.Add(new() { Clave = "children", Nombre = "Niños", Precio = n });
        if (s.PrecioTerceraEdad is double t) lista.Add(new() { Clave = "seniors", Nombre = "Tercera edad", Precio = t });
        if (s.PrecioEstudiante is double e) lista.Add(new() { Clave = "students", Nombre = "Estudiantes", Precio = e });
        foreach (var c in lista) { c.PropertyChanged += OnCantidadCambio; Categorias.Add(c); }
        ActualizarTotal();
    }

    private void OnCantidadCambio(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TicketCategoria.Cantidad)) return;
        ActualizarTotal();
        RenovarClave();
    }

    private int TotalPersonas => Categorias.Sum(c => c.Cantidad);

    private void ActualizarTotal()
    {
        TotalTexto = JsonCampos.Dinero(Categorias.Sum(c => c.Subtotal));
        OnPropertyChanged(nameof(ResumenSeleccion));
    }

    private void RenovarClave() => _idempotencyKey = Guid.NewGuid().ToString();

    // ── Ciclo de vida de la pantalla ──

    public async Task IniciarAsync(IDispatcher dispatcher)
    {
        var s = await _sesion.ObtenerAsync();
        HaySesion = s is not null;
        AvisoPersonal = s is { EsPersonal: true }
            ? $"Entraste como {s.RolTexto.ToLowerInvariant()}. La gestión de atracciones y reservas se hace en el panel web; aquí reservas como cliente."
            : null;
        if (s is not null)
        {
            Nombre ??= s.Nombre;
            Telefono ??= s.Telefono;
            Documento ??= s.Documento;
            Email ??= s.Email;
        }
        MetodoPago ??= MetodosPago[0];
        FechaMinima = DateTime.Today;
        if (Fecha is null || Fecha < DateTime.Today) Fecha = DateTime.Today;

        _sondeo ??= dispatcher.CreateTimer();
        _sondeo.Interval = ApiConfig.SondeoTurnos;
        _sondeo.Tick -= OnTick;
        _sondeo.Tick += OnTick;
        _sondeo.Start();
        await CargarTurnosAsync(silencioso: Turnos.Count > 0);
    }

    public void Detener() => _sondeo?.Stop();

    private async void OnTick(object? sender, EventArgs e) => await CargarTurnosAsync(silencioso: true);

    partial void OnFechaChanged(DateTime? value)
    {
        TurnoSeleccionado = null;
        Turnos.Clear();
        HayTurnos = false;
        RenovarClave();
        _ = CargarTurnosAsync(silencioso: false);
    }

    private async Task CargarTurnosAsync(bool silencioso)
    {
        if (Servicio is null || Fecha is not DateTime dia) return;
        var epoca = ++_epocaTurnos;
        if (!silencioso) { CargandoTurnos = true; MensajeTurnos = null; }
        try
        {
            var (turnos, motivo) = await _api.GetTurnosAsync(Servicio.Id, dia);
            if (epoca != _epocaTurnos) return; // llegó tarde: otra consulta más nueva ya respondió
            var elegido = TurnoSeleccionado?.Hora;
            Turnos.Clear();
            foreach (var t in turnos)
            {
                t.Seleccionado = t.Hora == elegido && t.Disponible;
                Turnos.Add(t);
            }
            // Valor por defecto inteligente: si no había turno elegido, se preselecciona el primero con cupos
            var preseleccion = Turnos.FirstOrDefault(t => t.Seleccionado) ?? (silencioso ? null : Turnos.FirstOrDefault(t => t.Disponible));
            if (preseleccion is not null) preseleccion.Seleccionado = true;
            TurnoSeleccionado = preseleccion;
            HayTurnos = Turnos.Count > 0;
            MensajeTurnos = turnos.Count == 0 ? motivo ?? "No hay salidas para esta fecha." : motivo;
        }
        catch (ApiException e)
        {
            if (!silencioso && epoca == _epocaTurnos) MensajeTurnos = $"No se pudieron cargar los turnos. {e.Message}";
        }
        finally
        {
            if (epoca == _epocaTurnos) CargandoTurnos = false;
        }
    }

    // ── Comandos ──

    [RelayCommand]
    private void SeleccionarTurno(TurnoModel? turno)
    {
        if (turno is null || !turno.Disponible) return;
        foreach (var t in Turnos) t.Seleccionado = ReferenceEquals(t, turno);
        TurnoSeleccionado = turno;
        RenovarClave();
        Error = null;
    }

    [RelayCommand]
    private void Incrementar(TicketCategoria? c)
    {
        if (c is null) return;
        if (TurnoSeleccionado is { } t && TotalPersonas >= t.Disponibles)
        {
            Error = $"El turno de las {t.Hora} solo tiene {t.Disponibles} {(t.Disponibles == 1 ? "cupo" : "cupos")}.";
            return;
        }
        c.Cantidad++;
        Error = null;
    }

    [RelayCommand]
    private void Decrementar(TicketCategoria? c)
    {
        if (c is null || c.Cantidad <= c.Minimo) return;
        c.Cantidad--;
        Error = null;
    }

    [RelayCommand]
    private Task IniciarSesionAsync() => Shell.Current.GoToAsync("login");

    [RelayCommand(AllowConcurrentExecutions = false)] // el botón se deshabilita mientras se envía: no hay doble toque
    private async Task ReservarAsync()
    {
        Error = null;
        if (Servicio is null) return;
        if (!HaySesion || await _sesion.ObtenerAsync() is null)
        {
            HaySesion = false;
            await Shell.Current.GoToAsync("login");
            return;
        }
        if (Validar() is string problema) { Error = problema; return; }

        var turno = TurnoSeleccionado!;
        var payload = new Dictionary<string, object>
        {
            ["date"] = Fecha!.Value.ToString("yyyy-MM-dd"),
            ["time"] = turno.Hora,
            ["ticket_count"] = TotalPersonas,
            ["customer_name"] = Nombre!.Trim(),
            ["customer_email"] = Email!.Trim(),
            ["customer_phone"] = Telefono!.Replace(" ", ""),
            ["customer_document"] = Documento!.Trim().ToUpperInvariant(),
            ["payment_method"] = (MetodoPago ?? MetodosPago[0]).Clave,
        };
        foreach (var c in Categorias.Where(c => c.Clave != "adults" && c.Cantidad > 0)) payload[c.Clave] = c.Cantidad;

        Enviando = true;
        try
        {
            var reserva = await _api.CrearReservaAsync(Servicio.Id, payload, _idempotencyKey);
            RenovarClave();
            await Shell.Current.GoToAsync("voucher", new Dictionary<string, object> { ["reserva"] = reserva, ["nueva"] = true });
        }
        catch (ApiException e) when (e.SinSesion)
        {
            HaySesion = false;
            Error = "Tu sesión venció. Inicia sesión de nuevo para reservar.";
        }
        catch (ApiException e)
        {
            Error = e.Status is 0 or >= 500
                ? $"{e.Message} Reintenta: no se duplicará tu reserva."
                : e.Message;
            if (e.Status == 409) await CargarTurnosAsync(silencioso: false); // cupos cambiaron
        }
        finally
        {
            Enviando = false;
        }
    }

    private string? Validar()
    {
        if (TurnoSeleccionado is not { } t) return "Elige un turno con cupos disponibles.";
        if (!Categorias.Any(c => c.Clave == "adults" && c.Cantidad >= 1)) return "Debe ir al menos 1 adulto.";
        if (TotalPersonas > t.Disponibles) return $"El turno de las {t.Hora} solo tiene {t.Disponibles} cupos.";
        if (string.IsNullOrWhiteSpace(Nombre) || !ReNombre.IsMatch(Nombre.Trim())) return "Escribe el nombre y apellido del titular.";
        if (string.IsNullOrWhiteSpace(Telefono) || !ReTelefono.IsMatch(Telefono.Replace(" ", ""))) return "Escribe un celular válido (09XXXXXXXX).";
        if (string.IsNullOrWhiteSpace(Documento)) return "Escribe la cédula o pasaporte del titular: se valida en el punto de encuentro.";
        if (string.IsNullOrWhiteSpace(Email)) return "Falta el correo del titular.";
        return null;
    }
}
