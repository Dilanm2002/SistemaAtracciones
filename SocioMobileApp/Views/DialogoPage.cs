using Microsoft.Maui.Controls.Shapes;

namespace SocioMobileApp.Views;

public enum TipoDialogo { Info, Exito, Peligro }

/// <summary>
/// Diálogo con el mismo diseño que el modal de la web en móviles (frontend/src/styles/components.css, .modal):
/// hoja inferior con fondo oscuro translúcido, título con botón de cerrar, texto y pie con botones a todo el ancho.
/// Reemplaza a los diálogos nativos de Android para que la app se vea como el sistema propio.
/// </summary>
public class DialogoPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _resultado = new();
    private readonly Border _hoja;
    private readonly BoxView _fondo;

    public Task<bool> Resultado => _resultado.Task;

    public DialogoPage(string titulo, string mensaje, string aceptar, string? cancelar, TipoDialogo tipo)
    {
        BackgroundColor = Colors.Transparent;
        // Ocupa toda la pantalla (también la franja de la barra de gestos): nada de la página de atrás se asoma
        SafeAreaEdges = SafeAreaEdges.None;
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);

        Color Recurso(string clave) => (Color)Application.Current!.Resources[clave];
        var (icono, fondoIcono) = tipo switch
        {
            TipoDialogo.Exito => ("ic_check.png", Recurso("Primary50")),
            TipoDialogo.Peligro => ("ic_alerta.png", Recurso("PeligroFondo")),
            _ => ("ic_info.png", Recurso("InfoFondo")),
        };

        _fondo = new BoxView { Color = Color.FromArgb("#8C0C1615"), Opacity = 0 };
        _fondo.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Cerrar(false)) });

        var cerrar = new ImageButton
        {
            Source = "ic_cancelado_gris.png", WidthRequest = 44, HeightRequest = 44, Padding = 10,
            BackgroundColor = Colors.Transparent, VerticalOptions = LayoutOptions.Start,
        };
        SemanticProperties.SetDescription(cerrar, "Cerrar");
        cerrar.Clicked += (_, _) => Cerrar(false);

        var cabeza = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
            ColumnSpacing = 12,
            Padding = new Thickness(22, 20, 12, 14),
        };
        cabeza.Add(new Border
        {
            WidthRequest = 40, HeightRequest = 40, StrokeThickness = 0, BackgroundColor = fondoIcono,
            StrokeShape = new RoundRectangle { CornerRadius = 20 }, VerticalOptions = LayoutOptions.Start,
            Content = new Image { Source = icono, WidthRequest = 22, HeightRequest = 22 },
        });
        cabeza.Add(new Label
        {
            Text = titulo, FontFamily = "Poppins600", FontSize = 19, TextColor = Recurso("Texto"), VerticalOptions = LayoutOptions.Center,
        }, 1);
        cabeza.Add(cerrar, 2);

        var cuerpo = new Label
        {
            Text = mensaje, FontSize = 15, LineHeight = 1.35, TextColor = Recurso("Texto2"), Padding = new Thickness(22, 16, 22, 20),
        };

        var pie = new Grid { ColumnSpacing = 10, Padding = new Thickness(22, 14, 22, 40), BackgroundColor = Recurso("Fondo") };
        var botonAceptar = new Button
        {
            Text = aceptar,
            BackgroundColor = tipo == TipoDialogo.Peligro ? Recurso("Peligro") : Recurso("Primary"),
            TextColor = Colors.White,
        };
        botonAceptar.Clicked += (_, _) => Cerrar(true);
        if (cancelar is not null)
        {
            pie.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)];
            var botonCancelar = new Button
            {
                Text = cancelar, BackgroundColor = Recurso("Superficie"), TextColor = Recurso("Texto"),
                BorderColor = Recurso("Borde"), BorderWidth = 1.2,
            };
            botonCancelar.Clicked += (_, _) => Cerrar(false);
            pie.Add(botonCancelar, 0);
            pie.Add(botonAceptar, 1);
        }
        else
        {
            pie.Add(botonAceptar);
        }

        _hoja = new Border
        {
            BackgroundColor = Recurso("Superficie"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(18, 18, 0, 0) },
            VerticalOptions = LayoutOptions.End,
            TranslationY = 400,
            Content = new VerticalStackLayout
            {
                Children =
                {
                    cabeza,
                    new BoxView { HeightRequest = 1, Color = Recurso("Borde") },
                    cuerpo,
                    new BoxView { HeightRequest = 1, Color = Recurso("Borde") },
                    pie,
                },
            },
        };
        SemanticProperties.SetHeadingLevel(cabeza, SemanticHeadingLevel.Level1);

        Content = new Grid { SafeAreaEdges = SafeAreaEdges.None, Children = { _fondo, _hoja } };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Misma animación que la web: fondo que aparece y hoja que sube (≈200 ms)
        await Task.WhenAll(_fondo.FadeToAsync(1, 160), _hoja.TranslateToAsync(0, 0, 220, Easing.CubicOut));
    }

    protected override bool OnBackButtonPressed()
    {
        Cerrar(false);
        return true;
    }

    private async void Cerrar(bool valor)
    {
        if (_resultado.Task.IsCompleted) return;
        _resultado.TrySetResult(valor);
        await Task.WhenAll(_fondo.FadeToAsync(0, 120), _hoja.TranslateToAsync(0, 400, 160, Easing.CubicIn));
        await Navigation.PopModalAsync(false);
    }
}

/// <summary>Atajos para abrir el diálogo desde los ViewModels.</summary>
public static class Dialogo
{
    public static async Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar, TipoDialogo tipo = TipoDialogo.Info)
    {
        var d = new DialogoPage(titulo, mensaje, aceptar, cancelar, tipo);
        await Shell.Current.Navigation.PushModalAsync(d, false);
        return await d.Resultado;
    }

    public static async Task AvisarAsync(string titulo, string mensaje, TipoDialogo tipo = TipoDialogo.Info, string aceptar = "Entendido")
    {
        var d = new DialogoPage(titulo, mensaje, aceptar, null, tipo);
        await Shell.Current.Navigation.PushModalAsync(d, false);
        await d.Resultado;
    }
}
