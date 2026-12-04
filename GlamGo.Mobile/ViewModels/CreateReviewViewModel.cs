using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.ViewModels;

public partial class CreateReviewViewModel : ObservableObject
{
    private readonly ReviewsService _reviews;

    private readonly List<FileResult> _fotos = new();

    private int _citaId;
    private int? _resenaCreadaId;
    private bool _publicando;
    private bool _finalizada;

    public ObservableCollection<ReviewPhotoPreview> Fotografias { get; }
        = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Estrella1))]
    [NotifyPropertyChangedFor(nameof(Estrella2))]
    [NotifyPropertyChangedFor(nameof(Estrella3))]
    [NotifyPropertyChangedFor(nameof(Estrella4))]
    [NotifyPropertyChangedFor(nameof(Estrella5))]
    [NotifyPropertyChangedFor(nameof(CalificacionTexto))]
    private int calificacion;

    [ObservableProperty]
    private string comentario = "";

    [ObservableProperty]
    private string fotografiasTexto =
        "Ninguna fotografía seleccionada";

    [ObservableProperty]
    private bool isPublishing;

    [ObservableProperty]
    private bool puedePublicar = true;

    [ObservableProperty]
    private bool puedeSeleccionarFotos = true;

    [ObservableProperty]
    private bool comentarioSoloLectura;

    [ObservableProperty]
    private string publicarTexto = "Publicar reseña";

    public string Estrella1 => Calificacion >= 1 ? "★" : "☆";
    public string Estrella2 => Calificacion >= 2 ? "★" : "☆";
    public string Estrella3 => Calificacion >= 3 ? "★" : "☆";
    public string Estrella4 => Calificacion >= 4 ? "★" : "☆";
    public string Estrella5 => Calificacion >= 5 ? "★" : "☆";

    public string CalificacionTexto =>
        Calificacion == 0
            ? "Selecciona de 1 a 5 estrellas"
            : $"{Calificacion} de 5 estrellas";

    public CreateReviewViewModel(ReviewsService reviews)
    {
        _reviews = reviews;
    }

    // =========================================
    // RECIBIR IDENTIFICADOR DE CITA
    // =========================================

    public void EstablecerCita(int citaId)
    {
        if (citaId <= 0)
            return;

        if (_citaId == citaId)
            return;

        _citaId = citaId;
        _resenaCreadaId = null;
        _finalizada = false;

        Calificacion = 0;
        Comentario = "";

        _fotos.Clear();
        Fotografias.Clear();

        FotografiasTexto =
            "Ninguna fotografía seleccionada";

        ComentarioSoloLectura = false;
        PuedePublicar = true;
        PuedeSeleccionarFotos = true;
        PublicarTexto = "Publicar reseña";
    }

    // =========================================
    // SELECCIONAR ESTRELLAS
    // =========================================

    [RelayCommand]
    private void SeleccionarEstrella(string? valor)
    {
        if (_publicando ||
            _finalizada ||
            _resenaCreadaId.HasValue)
        {
            return;
        }

        if (int.TryParse(valor, out int estrellas) &&
            estrellas >= 1 &&
            estrellas <= 5)
        {
            Calificacion = estrellas;
        }
    }

    // =========================================
    // SELECCIONAR FOTOGRAFÍAS
    // =========================================

    [RelayCommand]
    private async Task SeleccionarFotografiasAsync()
    {
        if (_publicando ||
            _finalizada ||
            !PuedeSeleccionarFotos)
        {
            return;
        }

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
                await AlertaAsync(
                    "Límite de fotografías",
                    "Puedes seleccionar como máximo 5 fotografías.");
                return;
            }

            foreach (var foto in nuevas)
            {
                string extension = Path
                    .GetExtension(foto.FileName)
                    .ToLowerInvariant();

                if (extension != ".jpg" &&
                    extension != ".jpeg" &&
                    extension != ".png" &&
                    extension != ".webp")
                {
                    await AlertaAsync(
                        "Formato no permitido",
                        "Selecciona fotografías JPG, PNG o WEBP.");
                    return;
                }

                // Validación adicional:
                // máximo 5 MB por fotografía.
                await using var archivo =
                    await foto.OpenReadAsync();

                if (archivo.CanSeek &&
                    archivo.Length > 5 * 1024 * 1024)
                {
                    await AlertaAsync(
                        "Fotografía demasiado grande",
                        $"{foto.FileName} supera los 5 MB permitidos.");
                    return;
                }
            }

            _fotos.Clear();
            _fotos.AddRange(nuevas);

            ActualizarFotografias();
        }
        catch (Exception ex)
        {
            await AlertaAsync(
                "Fotografías",
                ex.Message);
        }
    }

    // =========================================
    // VISTA PREVIA
    // =========================================

    private void ActualizarFotografias()
    {
        Fotografias.Clear();

        FotografiasTexto = _fotos.Count == 0
            ? "Ninguna fotografía seleccionada"
            : $"{_fotos.Count} de 5 fotografías seleccionadas";

        foreach (var foto in _fotos)
        {
            var fotoActual = foto;

            Fotografias.Add(new ReviewPhotoPreview
            {
                Nombre = fotoActual.FileName,

                Imagen = ImageSource.FromStream(
                    () => fotoActual.OpenReadAsync()
                        .GetAwaiter()
                        .GetResult())
            });
        }
    }

    // =========================================
    // PUBLICAR RESEÑA
    // =========================================

    [RelayCommand]
    private async Task PublicarAsync()
    {
        if (_publicando || _finalizada)
            return;

        if (_citaId <= 0)
        {
            await AlertaAsync(
                "Cita inválida",
                "No se recibió el identificador de la cita.");
            return;
        }

        if (!_resenaCreadaId.HasValue &&
            Calificacion == 0)
        {
            await AlertaAsync(
                "Calificación",
                "Selecciona de 1 a 5 estrellas.");
            return;
        }

        _publicando = true;

        IsPublishing = true;
        PuedePublicar = false;
        PuedeSeleccionarFotos = false;

        try
        {
            // Primero crear la reseña.
            if (!_resenaCreadaId.HasValue)
            {
                int id = await _reviews.CrearResenaAsync(
                    _citaId,
                    Calificacion,
                    Comentario ?? "");

                _resenaCreadaId = id;
                ComentarioSoloLectura = true;
            }

            // Después subir las fotografías.
            if (_fotos.Count > 0)
            {
                PublicarTexto = "Subiendo fotografías...";

                await _reviews.SubirFotosAsync(
                    _resenaCreadaId.Value,
                    _fotos);
            }

            _finalizada = true;

            await AlertaAsync(
                "Reseña publicada",
                "Tu reseña se publicó correctamente. " +
                "Gracias por compartir tu experiencia.");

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

            await AlertaAsync(
                "No se pudo completar la publicación",
                mensaje);
        }
        finally
        {
            _publicando = false;
            IsPublishing = false;

            if (!_finalizada)
            {
                PuedePublicar = true;
                PuedeSeleccionarFotos = true;

                PublicarTexto = _resenaCreadaId.HasValue
                    ? "Reintentar subida de fotografías"
                    : "Publicar reseña";
            }
        }
    }

    // =========================================
    // VOLVER
    // =========================================

    [RelayCommand]
    private async Task VolverAsync()
    {
        if (_publicando)
            return;

        await Shell.Current.GoToAsync("..");
    }

    // =========================================
    // ALERTAS
    // =========================================

    private static Task AlertaAsync(
        string titulo,
        string mensaje)
    {
        var pagina = Shell.Current?.CurrentPage;

        if (pagina == null)
            return Task.CompletedTask;

        return pagina.DisplayAlertAsync(
            titulo,
            mensaje,
            "Aceptar");
    }
}
