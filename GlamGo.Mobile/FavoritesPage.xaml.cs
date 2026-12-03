using System;
using System.Threading.Tasks;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace GlamGo.Mobile;

public partial class FavoritesPage : ContentPage
{
    private readonly FavoritosService _servicio = new();

    private bool _cargando;
    private bool _eliminando;

    private static readonly Color Rosa =
        Color.FromArgb("#D85C89");

    private static readonly Color Texto =
        Color.FromArgb("#2D2327");

    private static readonly Color TextoSecundario =
        Color.FromArgb("#665B60");

    private static readonly Color Borde =
        Color.FromArgb("#F0DEE5");

    private const string CorazonData =
        "M 12,21.35 L 10.55,20.03 " +
        "C 5.4,15.36 2,12.28 2,8.5 " +
        "C 2,5.42 4.42,3 7.5,3 " +
        "C 9.24,3 10.91,3.81 12,5.09 " +
        "C 13.09,3.81 14.76,3 16.5,3 " +
        "C 19.58,3 22,5.42 22,8.5 " +
        "C 22,12.28 18.6,15.36 13.45,20.04 Z";

    public FavoritesPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CargarAsync();
    }

    private async void OnRefreshing(
        object? sender,
        EventArgs e)
    {
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        if (_cargando)
        {
            Refrescar.IsRefreshing = false;
            return;
        }

        _cargando = true;

        LoadingLayout.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        try
        {
            var favoritos = await _servicio.ObtenerAsync();

            Lista.Children.Clear();

            int cantidad = favoritos.Count;

            CantidadLabel.Text = cantidad switch
            {
                0 => "Sin favoritos guardados",
                1 => "1 negocio favorito",
                _ => $"{cantidad} negocios favoritos"
            };

            if (cantidad == 0)
            {
                MostrarEstadoVacio();
                return;
            }

            foreach (var favorito in favoritos)
            {
                int negocioId = favorito.NegocioId;

                string nombreNegocio =
                    string.IsNullOrWhiteSpace(favorito.Nombre)
                        ? "Negocio de GlamGo"
                        : favorito.Nombre;

                // CONTENIDO DE LA TARJETA
                var contenido = new VerticalStackLayout
                {
                    Spacing = 14,
                    Padding = new Thickness(17, 18),
                    BackgroundColor = Colors.White
                };

                // ENCABEZADO
                var encabezado = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition
                        {
                            Width = GridLength.Star
                        },
                        new ColumnDefinition
                        {
                            Width = new GridLength(48)
                        }
                    },
                    ColumnSpacing = 8
                };

                // NOMBRE DEL NEGOCIO
                var nombre = new Label
                {
                    Text = nombreNegocio,
                    FontSize = 18,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Texto,
                    VerticalOptions = LayoutOptions.Center,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    MaxLines = 2
                };

                Grid.SetColumn(nombre, 0);
                encabezado.Children.Add(nombre);

                // CORAZÓN VECTORIAL
                var corazon = new Microsoft.Maui.Controls.Shapes.Path
                {
                    Data = (Geometry)new PathGeometryConverter()
                        .ConvertFromInvariantString(CorazonData)!,

                    Fill = Rosa,
                    Stroke = Rosa,
                    StrokeThickness = 1.7,
                    StrokeLineJoin = PenLineJoin.Round,

                    WidthRequest = 27,
                    HeightRequest = 27,

                    Aspect = Stretch.Uniform,

                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,

                    InputTransparent = true
                };

                // ZONA TÁCTIL DEL CORAZÓN
                var zonaCorazon = new Grid
                {
                    WidthRequest = 46,
                    HeightRequest = 46,
                    BackgroundColor = Colors.Transparent,
                    HorizontalOptions = LayoutOptions.End
                };

                zonaCorazon.Children.Add(corazon);

                var tocarCorazon = new TapGestureRecognizer();

                tocarCorazon.Tapped += async (_, _) =>
                {
                    if (_eliminando || _cargando)
                        return;

                    _eliminando = true;
                    zonaCorazon.IsEnabled = false;

                    try
                    {
                        bool confirmar = await DisplayAlertAsync(
                            "Eliminar favorito",
                            $"¿Quieres quitar a {nombreNegocio} " +
                            "de tus favoritos?",
                            "Sí, quitar",
                            "Cancelar");

                        if (!confirmar)
                            return;

                        await _servicio.QuitarAsync(negocioId);

                        await CargarAsync();
                    }
                    catch (Exception ex)
                    {
                        await DisplayAlertAsync(
                            "No se pudo eliminar",
                            ex.Message,
                            "Aceptar");
                    }
                    finally
                    {
                        _eliminando = false;
                        zonaCorazon.IsEnabled = true;
                    }
                };

                zonaCorazon.GestureRecognizers.Add(
                    tocarCorazon);

                Grid.SetColumn(zonaCorazon, 1);
                encabezado.Children.Add(zonaCorazon);

                contenido.Children.Add(encabezado);

                // BOTÓN VER SERVICIOS
                var verServicios = new Button
                {
                    Text = "Ver servicios",
                    BackgroundColor = Rosa,
                    TextColor = Colors.White,
                    CornerRadius = 12,
                    HeightRequest = 45,
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold
                };

                verServicios.Clicked += async (_, _) =>
                {
                    if (_cargando || _eliminando)
                        return;

                    verServicios.IsEnabled = false;

                    try
                    {
                        await Shell.Current.GoToAsync(
                            $"{nameof(SalonDetailPage)}" +
                            $"?negocioId={negocioId}");
                    }
                    catch (Exception ex)
                    {
                        await DisplayAlertAsync(
                            "Servicios",
                            ex.Message,
                            "Aceptar");
                    }
                    finally
                    {
                        verServicios.IsEnabled = true;
                    }
                };

                contenido.Children.Add(verServicios);

                // TARJETA
                var tarjeta = new Border
                {
                    BackgroundColor = Colors.White,
                    Stroke = Borde,
                    StrokeThickness = 1,

                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(18)
                    },

                    Content = contenido
                };

                Lista.Children.Add(tarjeta);
            }
        }
        catch (Exception ex)
        {
            Lista.Children.Clear();

            CantidadLabel.Text =
                "No se pudieron cargar los favoritos";

            MostrarError(ex.Message);
        }
        finally
        {
            _cargando = false;

            LoadingIndicator.IsRunning = false;
            LoadingLayout.IsVisible = false;

            Refrescar.IsRefreshing = false;
        }
    }

    private void MostrarEstadoVacio()
    {
        var contenedor = new VerticalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(20, 35),
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.White
        };

        contenedor.Children.Add(new Label
        {
            Text = "♡",
            FontSize = 48,
            TextColor = Rosa,
            HorizontalTextAlignment = TextAlignment.Center
        });

        contenedor.Children.Add(new Label
        {
            Text = "Todavía no tienes favoritos",
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            TextColor = Texto,
            HorizontalTextAlignment = TextAlignment.Center
        });

        contenedor.Children.Add(new Label
        {
            Text = "Explora los salones y toca el corazón " +
                   "de los que más te gusten.",
            FontSize = 13,
            TextColor = TextoSecundario,
            HorizontalTextAlignment = TextAlignment.Center
        });

        Lista.Children.Add(new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Borde,
            StrokeThickness = 1,

            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(18)
            },

            Content = contenedor
        });
    }

    private void MostrarError(string mensaje)
    {
        var contenedor = new VerticalStackLayout
        {
            Spacing = 14,
            Padding = new Thickness(20, 30),
            BackgroundColor = Colors.White
        };

        contenedor.Children.Add(new Label
        {
            Text = "No se pudieron cargar los favoritos",
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = Texto,
            HorizontalTextAlignment = TextAlignment.Center
        });

        contenedor.Children.Add(new Label
        {
            Text = mensaje,
            FontSize = 13,
            TextColor = Colors.DarkRed,
            HorizontalTextAlignment = TextAlignment.Center
        });

        var reintentar = new Button
        {
            Text = "Volver a intentar",
            BackgroundColor = Rosa,
            TextColor = Colors.White,
            CornerRadius = 12,
            HeightRequest = 45
        };

        reintentar.Clicked += async (_, _) =>
        {
            await CargarAsync();
        };

        contenedor.Children.Add(reintentar);

        Lista.Children.Add(new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Borde,
            StrokeThickness = 1,

            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(18)
            },

            Content = contenedor
        });
    }

    private async void OnBackTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (_eliminando)
            return;

        await Shell.Current.GoToAsync("..");
    }
}
