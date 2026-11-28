using SocioMobileApp.Services;

namespace SocioMobileApp.Views;

/// <summary>
/// Pantalla de arranque con el logo del sistema: revisa si hay una sesión guardada y vigente.
/// Con sesión va al catálogo; sin sesión, al inicio de sesión (la app no se usa sin iniciar sesión).
/// </summary>
public class InicioPage : ContentPage
{
    private readonly SesionService _sesion;
    private bool _decidido;

    public InicioPage(SesionService sesion)
    {
        _sesion = sesion;
        BackgroundColor = (Color)Application.Current!.Resources["Primary"];
        Content = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Spacing = 14,
            Children =
            {
                new Image { Source = "logo_descubre.png", WidthRequest = 96, HeightRequest = 96 },
                new Label
                {
                    FormattedText = new FormattedString
                    {
                        Spans =
                        {
                            new Span { Text = "Descubre", FontFamily = "Poppins600", FontSize = 28, TextColor = Colors.White },
                            new Span { Text = "EC", FontFamily = "Poppins700", FontSize = 28, TextColor = (Color)Application.Current!.Resources["Cta"] },
                        },
                    },
                    HorizontalTextAlignment = TextAlignment.Center,
                },
                new ActivityIndicator { IsRunning = true, Color = Colors.White, WidthRequest = 28, HeightRequest = 28, Margin = new Thickness(0, 12, 0, 0) },
            },
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_decidido) return;
        _decidido = true;
        // Navegar dentro de OnAppearing de la primera página deja la ventana en negro en Android:
        // se espera a que la ventana termine de dibujarse (el logo se ve un instante) y recién se decide.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), async () =>
        {
            var s = await _sesion.ObtenerAsync();
            await (s is null ? AppShell.IrAlAccesoAsync() : AppShell.IrAlCatalogoAsync());
        });
    }
}
