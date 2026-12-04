using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GlamGo.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class BookingPage : ContentPage, IQueryAttributable
{
    private readonly BookingViewModel _viewModel;

    public BookingPage(BookingViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        int negocioId = ObtenerIdQuery(query, "negocioId");
        int servicioId = ObtenerIdQuery(query, "servicioId");

        _viewModel.EstablecerParametros(
            negocioId,
            servicioId);
    }

    private static int ObtenerIdQuery(
        IDictionary<string, object> query,
        string clave)
    {
        if (!query.TryGetValue(clave, out var valor))
            return 0;

        string texto = Uri.UnescapeDataString(
            valor?.ToString() ?? "");

        return int.TryParse(texto, out int id) ? id : 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.InicializarAsync();
    }
}
