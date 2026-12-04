using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [RelayCommand]
    private async Task IrALoginAsync()
    {
        await Shell.Current.GoToAsync(nameof(LoginPage));
    }

    [RelayCommand]
    private async Task IrARegistroAsync()
    {
        await Shell.Current.GoToAsync(nameof(RegisterPage));
    }
}
