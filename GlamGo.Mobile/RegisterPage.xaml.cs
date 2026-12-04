using GlamGo.Mobile.ViewModels;

namespace GlamGo.Mobile;

public partial class RegisterPage : ContentPage
{
    public RegisterPage(RegisterViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
