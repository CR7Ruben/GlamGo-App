using GlamGo.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class MyReviewsPage : ContentPage
{
    private readonly MyReviewsViewModel _viewModel;

    public MyReviewsPage(MyReviewsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarResenasAsync();
    }
}
