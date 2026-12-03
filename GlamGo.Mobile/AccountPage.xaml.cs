using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile;

public partial class AccountPage : ContentPage
{
    private bool _cerrandoSesion;

    public AccountPage()
    {
        InitializeComponent();
    }

    // MI PERFIL
    private async void OnProfileClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(ProfilePage));
    }

    // MIS RESEÑAS
    private async void OnReviewsClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(MyReviewsPage));
    }

    // MIS CITAS
    private async void OnAppointmentsClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(MyAppointmentsPage));
    }

    // MIS FAVORITOS
    private async void OnFavoritesClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(FavoritesPage));
    }

    // CERRAR SESIÓN
    private async void OnLogoutClicked(
        object? sender,
        EventArgs e)
    {
        if (_cerrandoSesion)
            return;

        _cerrandoSesion = true;
        LogoutButton.IsEnabled = false;

        try
        {
            // Confirmar que el usuario desea salir
            bool confirmar = await DisplayAlertAsync(
                "Cerrar sesión",
                "¿Estás segura de que deseas cerrar " +
                "tu sesión en GlamGo?",
                "Sí, cerrar sesión",
                "Cancelar");

            if (!confirmar)
                return;

            // Eliminar el token JWT almacenado
            SecureStorage.Default.Remove("auth_token");

            await Shell.Current.GoToAsync("//MainPage");

            // Mostrar el inicio de sesión.
            await Shell.Current.GoToAsync(
                nameof(LoginPage));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Cerrar sesión",
                "Ocurrió un problema al cerrar " +
                "la sesión: " + ex.Message,
                "Aceptar");
        }
        finally
        {
            _cerrandoSesion = false;
            LogoutButton.IsEnabled = true;
        }
    }
}
