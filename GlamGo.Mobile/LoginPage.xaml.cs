using GlamGo.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
