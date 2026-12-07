using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Graphics;

namespace GlamGo.Mobile.Models;

public partial class NegocioTarjeta : ObservableObject
{
    // ESTADO DE FAVORITOS

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorCorazon))]
    [NotifyPropertyChangedFor(nameof(TextoFavorito))]
    [NotifyPropertyChangedFor(nameof(IconoFavorito))]
    [NotifyPropertyChangedFor(nameof(ColorIconoFavorito))]
    private bool esFavorito;

    // DATOS DEL NEGOCIO

    public int Id { get; }

    public string Nombre { get; }

    public string? PortadaUrl { get; }

    public string DescripcionVisible { get; }

    public string UbicacionVisible { get; }

    // CALIFICACIONES

    public double? CalificacionPromedio { get; }

    public int? TotalResenas { get; }

    public bool TieneCalificacion =>
        CalificacionPromedio.HasValue &&
        TotalResenas.GetValueOrDefault() > 0;

    public string CalificacionTexto =>
        TieneCalificacion
            ? $"★ {CalificacionPromedio!.Value:0.0}"
            : "Sin calificaciones";

    public string ResenasTexto =>
        TotalResenas.GetValueOrDefault() > 0
            ? $"({TotalResenas} reseñas)"
            : "";

    // IMAGEN DEL NEGOCIO

    public bool TienePortada =>
        !string.IsNullOrWhiteSpace(PortadaUrl);

    public bool SinPortada => !TienePortada;

    // CORAZÓN DE FAVORITOS

    public string IconoFavorito =>
        EsFavorito ? "♥" : "♡";

    public Color ColorIconoFavorito =>
        EsFavorito
            ? Color.FromArgb("#A44E68")
            : Color.FromArgb("#655C60");

    // Compatibilidad con el diseño anterior

    public Color ColorCorazon =>
        EsFavorito
            ? Color.FromArgb("#A44E68")
            : Colors.Transparent;

    public string TextoFavorito =>
        EsFavorito
            ? "Quitar de favoritos"
            : "Agregar a favoritos";

    // CONSTRUCTOR

    public NegocioTarjeta(Negocio negocio)
    {
        Id = negocio.Id;

        Nombre = negocio.Nombre;

        PortadaUrl = negocio.PortadaUrl;

        DescripcionVisible = negocio.DescripcionVisible;

        UbicacionVisible = negocio.UbicacionVisible;

        CalificacionPromedio =
            negocio.CalificacionPromedio;

        TotalResenas =
            negocio.TotalResenas;
    }
}
