using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile.ViewModels;

public partial class FavoritesViewModel : ObservableObject
{
    private readonly FavoritosService _servicio;

    private bool _cargando;
    private bool _eliminando;

    public ObservableCollection<FavoritoItem> Favoritos { get; } = new();

    [ObservableProperty]
    private string cantidadTexto = "";

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool isRefreshing;

    [ObservableProperty]
    private bool mostrarVacio;

    [ObservableProperty]
    private bool mostrarError;

    [ObservableProperty]
    private string mensajeError = "";

    [ObservableProperty]
    private bool isBusy;

    public FavoritesViewModel(FavoritosService servicio)
    {
        _servicio = servicio;
    }

    // ========================================
    // CONSULTAR FAVORITOS
    // ========================================

    [RelayCommand]
    public async Task CargarAsync()
    {
        if (_cargando)
        {
            IsRefreshing = false;
            return;
        }

        _cargando = true;
        IsLoading = true;

        MostrarError = false;
        MostrarVacio = false;
        MensajeError = "";

        try
        {
            var favoritos = await _servicio.ObtenerAsync();

            Favoritos.Clear();

            foreach (var favorito in favoritos)
            {
                Favoritos.Add(new FavoritoItem
                {
                    NegocioId = favorito.NegocioId,
                    Nombre = favorito.Nombre
                });
            }

            int cantidad = Favoritos.Count;

            CantidadTexto = cantidad switch
            {
                0 => "Sin favoritos guardados",
                1 => "1 negocio favorito",
                _ => $"{cantidad} negocios favoritos"
            };

            MostrarVacio = cantidad == 0;
        }
        catch (Exception ex)
        {
            Favoritos.Clear();

            CantidadTexto =
                "No se pudieron cargar los favoritos";

            MensajeError = ex.Message;
            MostrarError = true;
        }
        finally
        {
            _cargando = false;
            IsLoading = false;
            IsRefreshing = false;
        }
    }

    // ========================================
    // ELIMINAR FAVORITO
    // ========================================

    [RelayCommand]
    private async Task QuitarFavoritoAsync(FavoritoItem? favorito)
    {
        if (favorito == null ||
            _eliminando ||
            _cargando)
        {
            return;
        }

        _eliminando = true;
        IsBusy = true;

        try
        {
            bool confirmar = await ConfirmarAsync(
                "Eliminar favorito",
                $"¿Quieres quitar a {favorito.NombreMostrar} " +
                "de tus favoritos?",
                "Sí, quitar",
                "Cancelar");

            if (!confirmar)
                return;

            await _servicio.QuitarAsync(favorito.NegocioId);

            await CargarAsync();
        }
        catch (Exception ex)
        {
            await AlertaAsync(
                "No se pudo eliminar",
                ex.Message);
        }
        finally
        {
            _eliminando = false;
            IsBusy = false;
        }
    }

    // ========================================
    // VER SERVICIOS
    // ========================================

    [RelayCommand]
    private async Task VerServiciosAsync(FavoritoItem? favorito)
    {
        if (favorito == null ||
            _cargando ||
            _eliminando)
        {
            return;
        }

        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(SalonDetailPage)}" +
                $"?negocioId={favorito.NegocioId}");
        }
        catch (Exception ex)
        {
            await AlertaAsync(
                "Servicios",
                ex.Message);
        }
    }

    // ========================================
    // VOLVER
    // ========================================

    [RelayCommand]
    private async Task VolverAsync()
    {
        if (_eliminando)
            return;

        await Shell.Current.GoToAsync("..");
    }

    // ========================================
    // DIÁLOGOS
    // ========================================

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

    private static Task<bool> ConfirmarAsync(
        string titulo,
        string mensaje,
        string aceptar,
        string cancelar)
    {
        var pagina = Shell.Current?.CurrentPage;

        if (pagina == null)
            return Task.FromResult(false);

        return pagina.DisplayAlertAsync(
            titulo,
            mensaje,
            aceptar,
            cancelar);
    }
}
