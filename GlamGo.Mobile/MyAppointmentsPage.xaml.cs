using GlamGo.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class MyAppointmentsPage : ContentPage
{
    private readonly MyAppointmentsViewModel _viewModel;

    public MyAppointmentsPage(MyAppointmentsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.ActualizarAlRegresarAsync();
    }
}
