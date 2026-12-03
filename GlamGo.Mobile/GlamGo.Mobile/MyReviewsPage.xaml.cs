using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class MyReviewsPage : ContentPage
{
    private readonly MyReviewsService _reviewsService = new();

    public ObservableCollection<MyReview> Resenas { get; } = new();

    private bool _cargando;

    public MyReviewsPage()
    {
        InitializeComponent();

        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CargarResenasAsync();
    }

    private async Task CargarResenasAsync()
    {
        if (_cargando)
            return;

        _cargando = true;

        LoadingLayout.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        try
        {
            List<MyReview> resenas =
                await _reviewsService.ObtenerMisResenasAsync();

            Resenas.Clear();

            foreach (var resena in resenas)
            {
                Resenas.Add(resena);
            }

            ReviewsCountLabel.Text = Resenas.Count switch
            {
                0 => "Todavía no has publicado reseñas",
                1 => "1 reseña publicada",
                _ => $"{Resenas.Count} reseñas publicadas"
            };
        }
        catch (Exception ex)
        {
            ReviewsCountLabel.Text =
                "No se pudieron cargar las reseñas";

            await DisplayAlertAsync(
                "Error al consultar reseñas",
                ex.Message,
                "Aceptar");
        }
        finally
        {
            _cargando = false;

            LoadingIndicator.IsRunning = false;
            LoadingLayout.IsVisible = false;

            ReviewsRefreshView.IsRefreshing = false;
        }
    }

    private async void OnRefreshing(
        object sender,
        EventArgs e)
    {
        await CargarResenasAsync();
    }

    private async void OnBackTapped(
        object sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
