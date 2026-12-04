using System;
using System.Collections.Generic;
using GlamGo.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class CreateReviewPage : ContentPage, IQueryAttributable
{
    private readonly CreateReviewViewModel _viewModel;

    public CreateReviewPage(CreateReviewViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (query.TryGetValue("citaId", out var valor) &&
            int.TryParse(
                Uri.UnescapeDataString(
                    valor?.ToString() ?? ""),
                out int citaId))
        {
            _viewModel.EstablecerCita(citaId);
        }
    }
}
