using Microsoft.Extensions.Logging;
using SocioMobileApp.Services;
using SocioMobileApp.ViewModels;
using SocioMobileApp.Views;

namespace SocioMobileApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Fechas y textos en español de Ecuador, sin depender del idioma del teléfono
        var cultura = new System.Globalization.CultureInfo("es-EC");
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = cultura;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = cultura;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                // Las mismas fuentes de la web: Open Sans (texto) y Poppins (títulos)
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("Poppins-600.ttf", "Poppins600");
                fonts.AddFont("Poppins-700.ttf", "Poppins700");
            });

#if ANDROID
        // Los campos se dibujan dentro de un borde propio: se quita la línea inferior de Android
        void SinLinea(Android.Views.View v) =>
            v.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SinLinea", (h, _) => SinLinea(h.PlatformView));
        Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("SinLinea", (h, _) => SinLinea(h.PlatformView));
        Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("SinLinea", (h, _) => SinLinea(h.PlatformView));
#endif

        // Servicios: un solo HttpClient y una sola sesión para toda la app
        builder.Services.AddSingleton<SesionService>();
        builder.Services.AddSingleton<ApiService>();

        // El catálogo conserva su lista al volver de otras pantallas; las demás se crean cada vez
        builder.Services.AddSingleton<CatalogoViewModel>();
        builder.Services.AddSingleton<CatalogoPage>();
        builder.Services.AddTransient<DetalleViewModel>();
        builder.Services.AddTransient<DetallePage>();
        builder.Services.AddTransient<InicioPage>();
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegistroViewModel>();
        builder.Services.AddTransient<RegistroPage>();
        // «Mis Reservas» se conserva: al volver, la lista aparece al instante y se actualiza en segundo plano
        builder.Services.AddSingleton<MisReservasViewModel>();
        builder.Services.AddSingleton<MisReservasPage>();
        builder.Services.AddTransient<VoucherViewModel>();
        builder.Services.AddTransient<VoucherQrPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
