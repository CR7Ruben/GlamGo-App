using System;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace GlamGo.Mobile.ViewModels;

public partial class ForgotPasswordViewModel : ObservableObject
{
    private readonly PasswordRecoveryService _recoveryService;

    [ObservableProperty]
    private string correo = string.Empty;

    [ObservableProperty]
    private bool enviando;

    [ObservableProperty]
    private bool mostrarMensaje;

    [ObservableProperty]
    private string mensaje = string.Empty;

    [ObservableProperty]
    private Color colorMensaje = Color.FromArgb("#B94A48");

    public ForgotPasswordViewModel(
        PasswordRecoveryService recoveryService)
    {
        _recoveryService = recoveryService;
    }

    public bool PuedeEnviar => !Enviando;

    public string TextoBoton => Enviando
        ? "Enviando..."
        : "Enviar enlace de recuperación";

    partial void OnEnviandoChanged(bool value)
    {
        OnPropertyChanged(nameof(PuedeEnviar));
        OnPropertyChanged(nameof(TextoBoton));
    }

    private void EstablecerMensaje(
        string texto,
        bool exito)
    {
        Mensaje = texto;

        ColorMensaje = exito
            ? Color.FromArgb("#247A52")
            : Color.FromArgb("#B94A48");

        MostrarMensaje = true;
    }

    [RelayCommand]
    private async Task EnviarRecuperacionAsync()
    {
        if (Enviando)
            return;

        MostrarMensaje = false;

        string email = Correo?.Trim() ?? string.Empty;

        if (email.Length > 160 ||
            !Regex.IsMatch(
                email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            EstablecerMensaje(
                "Ingresa un correo electrónico válido.",
                false);
            return;
        }

        Enviando = true;

        try
        {
            var resultado =
                await _recoveryService
                    .SolicitarRecuperacionAsync(email);

            if (!resultado.Exito)
            {
                EstablecerMensaje(
                    resultado.Mensaje,
                    false);
                return;
            }

            EstablecerMensaje(
                resultado.Mensaje,
                true);

            await Shell.Current.DisplayAlertAsync(
                "Solicitud recibida",
                resultado.Mensaje +
                "\n\nRevisa tu correo y la carpeta de spam.",
                "Aceptar");
        }
        catch (TaskCanceledException)
        {
            EstablecerMensaje(
                "La conexión tardó demasiado. " +
                "Inténtalo nuevamente.",
                false);
        }
        catch (HttpRequestException)
        {
            EstablecerMensaje(
                "No se pudo conectar con GlamGo. " +
                "Verifica tu conexión a Internet.",
                false);
        }
        catch (JsonException)
        {
            EstablecerMensaje(
                "La respuesta del servidor no es válida.",
                false);
        }
        catch (Exception)
        {
            EstablecerMensaje(
                "Ocurrió un error al solicitar " +
                "la recuperación de contraseña.",
                false);
        }
        finally
        {
            Enviando = false;
        }
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
