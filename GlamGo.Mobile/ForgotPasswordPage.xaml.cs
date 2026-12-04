using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class ForgotPasswordPage : ContentPage
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private bool _enviando;

    public ForgotPasswordPage()
    {
        InitializeComponent();
    }

    private async void OnSendClicked(
        object? sender,
        EventArgs e)
    {
        if (_enviando)
            return;

        string correo = (EmailEntry.Text ?? "").Trim();

        MessageLabel.IsVisible = false;

        if (correo.Length > 160 ||
            !Regex.IsMatch(
                correo,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            MostrarMensaje(
                "Ingresa un correo electrónico válido.",
                false);
            return;
        }

        _enviando = true;

        SendButton.IsEnabled = false;
        SendButton.Text = "Enviando...";

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        try
        {
            using var respuesta = await Http.PostAsJsonAsync(
                "api/auth/forgot-password",
                new
                {
                    email = correo
                });

            string contenido =
                await respuesta.Content.ReadAsStringAsync();

            using var documento =
                JsonDocument.Parse(contenido);

            JsonElement raiz = documento.RootElement;

            string mensaje =
                "Si el correo está registrado, recibirás " +
                "instrucciones para recuperar tu contraseña.";

            if (raiz.TryGetProperty(
                    "message",
                    out var propiedadMensaje) &&
                propiedadMensaje.ValueKind ==
                    JsonValueKind.String)
            {
                mensaje = propiedadMensaje.GetString()
                    ?? mensaje;
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                MostrarMensaje(mensaje, false);
                return;
            }

            if (raiz.TryGetProperty(
                    "success",
                    out var success) &&
                success.ValueKind == JsonValueKind.False)
            {
                MostrarMensaje(mensaje, false);
                return;
            }

            MostrarMensaje(mensaje, true);

            await DisplayAlertAsync(
                "Solicitud recibida",
                mensaje +
                "\n\nRevisa tu correo y la carpeta de spam.",
                "Aceptar");
        }
        catch (TaskCanceledException)
        {
            MostrarMensaje(
                "La conexión tardó demasiado. " +
                "Inténtalo nuevamente.",
                false);
        }
        catch (HttpRequestException)
        {
            MostrarMensaje(
                "No se pudo conectar con GlamGo. " +
                "Verifica tu conexión a Internet.",
                false);
        }
        catch (JsonException)
        {
            MostrarMensaje(
                "La respuesta del servidor no es válida.",
                false);
        }
        catch (Exception)
        {
            MostrarMensaje(
                "Ocurrió un error al solicitar " +
                "la recuperación de contraseña.",
                false);
        }
        finally
        {
            _enviando = false;

            SendButton.IsEnabled = true;
            SendButton.Text =
                "Enviar enlace de recuperación";

            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
        }
    }

    private void MostrarMensaje(
        string mensaje,
        bool exito)
    {
        MessageLabel.Text = mensaje;

        MessageLabel.TextColor = exito
            ? Color.FromArgb("#247A52")
            : Color.FromArgb("#B94A48");

        MessageLabel.IsVisible = true;
    }

    private async void OnBackClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
