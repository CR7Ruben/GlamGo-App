using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile;

public partial class CreateReviewPage : ContentPage, IQueryAttributable
{
    private readonly ReviewsService _reviews = new();

    private readonly List<FileResult> _fotos = new();

    private int _citaId;
    private int _calificacion;
    private int? _resenaCreadaId;
    private bool _publicando;
    private bool _finalizada;

    public CreateReviewPage()
    {
        InitializeComponent();
        ActualizarEstrellas();
    }

    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (query.TryGetValue("citaId", out var valor) &&
            int.TryParse(
                Uri.UnescapeDataString(valor?.ToString() ?? ""),
                out int id))
        {
            _citaId = id;
        }
    }

    private void OnStarTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (_publicando || _resenaCreadaId.HasValue)
            return;

        if (int.TryParse(
            e.Parameter?.ToString(),
            out int valor))
        {
            _calificacion = valor;
            ActualizarEstrellas();
        }
    }

    private void ActualizarEstrellas()
    {
        Label[] estrellas =
        {
            Star1, Star2, Star3, Star4, Star5
        };

        for (int i = 0; i < estrellas.Length; i++)
        {
            estrellas[i].Text =
                i < _calificacion ? "★" : "☆";
        }

        RatingLabel.Text = _calificacion == 0
            ? "Selecciona de 1 a 5 estrellas"
            : $"{_calificacion} de 5 estrellas";
    }

    private async void OnSelectPhotosClicked(
        object? sender,
        EventArgs e)
    {
        if (_publicando || _finalizada)
            return;

        try
        {
            var seleccion = await FilePicker.Default
                .PickMultipleAsync(new PickOptions
                {
                    PickerTitle = "Selecciona fotografías",
                    FileTypes = FilePickerFileType.Images
                });

            if (seleccion == null)
                return;

            var nuevas = seleccion.ToList();

            if (nuevas.Count > 5)
            {
                await DisplayAlertAsync(
                    "Límite de fotografías",
                    "Puedes seleccionar como máximo 5 fotografías.",
                    "Aceptar");
                return;
            }

            foreach (var foto in nuevas)
            {
                string extension = System.IO.Path
                    .GetExtension(foto.FileName)
                    .ToLowerInvariant();

                if (extension != ".jpg" &&
                    extension != ".jpeg" &&
                    extension != ".png" &&
                    extension != ".webp")
                {
                    await DisplayAlertAsync(
                        "Formato no permitido",
                        "Selecciona fotografías JPG, PNG o WEBP.",
                        "Aceptar");
                    return;
                }
            }

            _fotos.Clear();
            _fotos.AddRange(nuevas);

            ActualizarFotografias();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Fotografías",
                ex.Message,
                "Aceptar");
        }
    }

    private void ActualizarFotografias()
    {
        PhotosPreview.Children.Clear();

        PhotosCountLabel.Text = _fotos.Count == 0
            ? "Ninguna fotografía seleccionada"
            : $"{_fotos.Count} de 5 fotografías seleccionadas";

        foreach (var foto in _fotos)
        {
            var nombre = new Label
            {
                Text = foto.FileName,
                FontSize = 11,
                TextColor = Color.FromArgb("#665B60"),
                LineBreakMode = LineBreakMode.TailTruncation,
                WidthRequest = 100
            };

            var imagen = new Image
            {
                WidthRequest = 100,
                HeightRequest = 100,
                Aspect = Aspect.AspectFill
            };

            imagen.Source = ImageSource.FromStream(
                () => foto.OpenReadAsync().GetAwaiter().GetResult());

            var tarjeta = new VerticalStackLayout
            {
                Spacing = 5,
                Margin = new Thickness(0, 0, 10, 10),
                WidthRequest = 100
            };

            tarjeta.Children.Add(imagen);
            tarjeta.Children.Add(nombre);

            PhotosPreview.Children.Add(tarjeta);
        }
    }

    private async void OnPublishClicked(
        object? sender,
        EventArgs e)
    {
        if (_publicando || _finalizada)
            return;

        if (_citaId <= 0)
        {
            await DisplayAlertAsync(
                "Cita inválida",
                "No se recibió el identificador de la cita.",
                "Aceptar");
            return;
        }

        if (!_resenaCreadaId.HasValue && _calificacion == 0)
        {
            await DisplayAlertAsync(
                "Calificación",
                "Selecciona de 1 a 5 estrellas.",
                "Aceptar");
            return;
        }

        _publicando = true;
        PublishButton.IsEnabled = false;
        PublishingIndicator.IsVisible = true;
        PublishingIndicator.IsRunning = true;

        try
        {
            if (!_resenaCreadaId.HasValue)
            {
                int id = await _reviews.CrearResenaAsync(
                    _citaId,
                    _calificacion,
                    CommentEditor.Text ?? "");

                _resenaCreadaId = id;
                CommentEditor.IsReadOnly = true;
            }

            if (_fotos.Count > 0)
            {
                PublishButton.Text = "Subiendo fotografías...";

                await _reviews.SubirFotosAsync(
                    _resenaCreadaId.Value,
                    _fotos);
            }

            _finalizada = true;

            await DisplayAlertAsync(
                "Reseña publicada",
                "Tu reseña se publicó correctamente. " +
                "Gracias por compartir tu experiencia.",
                "Aceptar");

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            string mensaje = _resenaCreadaId.HasValue
                ? "Tu reseña ya fue creada. Si las fotografías " +
                  "no se subieron, puedes intentar subirlas " +
                  "nuevamente desde esta pantalla.\n\n" +
                  ex.Message
                : ex.Message;

            await DisplayAlertAsync(
                "No se pudo completar la publicación",
                mensaje,
                "Aceptar");
        }
        finally
        {
            _publicando = false;
            PublishingIndicator.IsRunning = false;
            PublishingIndicator.IsVisible = false;

            if (!_finalizada)
            {
                PublishButton.IsEnabled = true;
                PublishButton.Text = _resenaCreadaId.HasValue
                    ? "Reintentar subida de fotografías"
                    : "Publicar reseña";
            }
        }
    }

    private async void OnBackTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (_publicando)
            return;

        await Shell.Current.GoToAsync("..");
    }
}
