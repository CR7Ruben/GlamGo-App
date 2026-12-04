using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile.ViewModels;

public partial class MyReviewsViewModel : ObservableObject
{
    private readonly MyReviewsService _reviewsService;

    private bool _cargando;

    public ObservableCollection<MyReview> Resenas { get; } = new();

    [ObservableProperty]
    private string cantidadTexto = "Cargando reseñas...";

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

    public MyReviewsViewModel(MyReviewsService reviewsService)
    {
        _reviewsService = reviewsService;
    }

    // =========================================
    // CARGAR MIS RESEÑAS
    // =========================================

    [RelayCommand]
    public async Task CargarResenasAsync()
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
            var resenas =
                await _reviewsService.ObtenerMisResenasAsync();

            Resenas.Clear();

            foreach (var resena in resenas)
            {
                Resenas.Add(resena);
            }

            CantidadTexto = Resenas.Count switch
            {
                0 => "Todavía no has publicado reseñas",
                1 => "1 reseña publicada",
                _ => $"{Resenas.Count} reseñas publicadas"
            };

            MostrarVacio = Resenas.Count == 0;
        }
        catch (Exception ex)
        {
            Resenas.Clear();

            CantidadTexto =
                "No se pudieron cargar las reseñas";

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

    // =========================================
    // VOLVER
    // =========================================

    [RelayCommand]
    private async Task VolverAsync()
    {
        try
        {
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            var pagina = Shell.Current?.CurrentPage;

            if (pagina != null)
            {
                await pagina.DisplayAlertAsync(
                    "Navegación",
                    ex.Message,
                    "Aceptar");
            }
        }
    }
}
