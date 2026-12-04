using CommunityToolkit.Mvvm.ComponentModel;
using GlamGo.Mobile.Models;
using Microsoft.Maui.Graphics;

namespace GlamGo.Mobile.Models;

public partial class NegocioTarjeta : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorCorazon))]
    [NotifyPropertyChangedFor(nameof(TextoFavorito))]
    private bool esFavorito;

    public int Id { get; }

    public string Nombre { get; }

    public string? PortadaUrl { get; }

    public string DescripcionVisible { get; }

    public string UbicacionVisible { get; }

    public bool TienePortada =>
        !string.IsNullOrWhiteSpace(PortadaUrl);

    public bool SinPortada => !TienePortada;

    public Color ColorCorazon =>
        EsFavorito
            ? Color.FromArgb("#D85C89")
            : Colors.Transparent;

    public string TextoFavorito =>
        EsFavorito
            ? "Quitar de favoritos"
            : "Agregar a favoritos";

    public NegocioTarjeta(Negocio negocio)
    {
        Id = negocio.Id;
        Nombre = negocio.Nombre;
        PortadaUrl = negocio.PortadaUrl;
        DescripcionVisible = negocio.DescripcionVisible;
        UbicacionVisible = negocio.UbicacionVisible;
    }
}
