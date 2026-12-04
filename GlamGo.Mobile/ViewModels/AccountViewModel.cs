using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.ViewModels;

public partial class AccountViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeCerrarSesion))]
    private bool cerrandoSesion;

    public bool PuedeCerrarSesion => !CerrandoSesion;

    // =========================================
    // MI PERFIL
    // =========================================

    [RelayCommand]
    private async Task AbrirPerfilAsync()
    {
        await NavegarAsync(nameof(ProfilePage));
    }

    // =========================================
    // MIS RESEÑAS
    // =========================================

    [RelayCommand]
    private async Task AbrirResenasAsync()
    {
        await NavegarAsync(nameof(MyReviewsPage));
    }

    // =========================================
    // MIS CITAS
    // =========================================

    [RelayCommand]
    private async Task AbrirCitasAsync()
    {
        await NavegarAsync(nameof(MyAppointmentsPage));
    }

    // =========================================
    // MIS FAVORITOS
    // =========================================

    [RelayCommand]
    private async Task AbrirFavoritosAsync()
    {
        await NavegarAsync(nameof(FavoritesPage));
    }

    // =========================================
    // NAVEGACIÓN
    // =========================================

    private static async Task NavegarAsync(string ruta)
    {
        try
        {
            await Shell.Current.GoToAsync(ruta);
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Navegación",
                "No se pudo abrir la pantalla: " + ex.Message);
        }
    }

    // =========================================
    // CERRAR SESIÓN
    // =========================================

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        if (CerrandoSesion)
            return;

        CerrandoSesion = true;

        try
        {
            var pagina = Shell.Current?.CurrentPage;

            if (pagina == null)
                return;

            bool confirmar = await pagina.DisplayAlertAsync(
                "Cerrar sesión",
                "¿Estás segura de que deseas cerrar " +
                "tu sesión en GlamGo?",
                "Sí, cerrar sesión",
                "Cancelar");

            if (!confirmar)
                return;

            // Eliminar el JWT almacenado.
            SecureStorage.Default.Remove("auth_token");

            // Volver a la raíz para retirar las
            // pantallas privadas del historial.
            await Shell.Current.GoToAsync("//MainPage");

            // Mostrar la pantalla de inicio de sesión.
            await Shell.Current.GoToAsync(nameof(LoginPage));
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Cerrar sesión",
                "Ocurrió un problema al cerrar " +
                "la sesión: " + ex.Message);
        }
        finally
        {
            CerrandoSesion = false;
        }
    }

    // =========================================
    // ALERTAS
    // =========================================

    private static Task MostrarAlertaAsync(
        string titulo,
        string mensaje)
    {
        var pagina = Shell.Current?.CurrentPage;

        if (pagina == null)
            return Task.CompletedTask;

        return pagina.DisplayAlertAsync(
            titulo,
            mensaje,
            "Aceptar");
    }
}
