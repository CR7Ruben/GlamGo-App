using GlamGo.Mobile.ViewModels;

namespace GlamGo.Mobile;

public partial class ForgotPasswordPage : ContentPage
{
    public ForgotPasswordPage(
        ForgotPasswordViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
