using System;
using System.Collections.Generic;
using GlamGo.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class SalonDetailPage : ContentPage, IQueryAttributable
{
    private readonly SalonDetailViewModel _viewModel;

    public SalonDetailPage(SalonDetailViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    // =========================================
    // RECIBIR ID DESDE HOMEPAGE
    // =========================================

    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (!query.TryGetValue("negocioId", out var valor))
            return;

        string texto = Uri.UnescapeDataString(
            valor?.ToString() ?? "");

        if (int.TryParse(texto, out int id) && id > 0)
        {
            _viewModel.EstablecerNegocioId(id);
        }
    }

    // =========================================
    // CARGAR INFORMACIÓN AL ABRIR
    // =========================================

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.InicializarAsync();
    }
}
