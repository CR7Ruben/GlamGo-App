using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile;

public partial class ProfilePage : ContentPage
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private bool _ocupado;

    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarPerfilAsync();
    }

    private static async Task<string> ObtenerTokenAsync()
    {
        string? token =
            await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new Exception(
                "Tu sesión no está disponible. Inicia sesión nuevamente.");

        return token;
    }

    private static async Task<JsonElement> EnviarAsync(
        HttpMethod metodo,
        string ruta,
        object? datos = null)
    {
        string token = await ObtenerTokenAsync();

        using var solicitud =
            new HttpRequestMessage(metodo, ruta);

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        if (datos != null)
            solicitud.Content = JsonContent.Create(datos);

        using var respuesta = await Http.SendAsync(solicitud);

        string contenido =
            await respuesta.Content.ReadAsStringAsync();

        using var documento = JsonDocument.Parse(contenido);
        var raiz = documento.RootElement;

        string mensaje = LeerTexto(raiz, "message")
            ?? $"Error HTTP {(int)respuesta.StatusCode}";

        if (!respuesta.IsSuccessStatusCode ||
            (raiz.TryGetProperty("success", out var success) &&
             success.ValueKind == JsonValueKind.False))
        {
            throw new Exception(mensaje);
        }

        return raiz.Clone();
    }

    private static string? LeerTexto(
        JsonElement elemento,
        string propiedad)
    {
        if (elemento.ValueKind == JsonValueKind.Object &&
            elemento.TryGetProperty(propiedad, out var valor))
        {
            if (valor.ValueKind == JsonValueKind.String)
                return valor.GetString();

            if (valor.ValueKind == JsonValueKind.Number)
                return valor.ToString();
        }

        return null;
    }

    private void MostrarPerfil(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("data", out var usuario) ||
            usuario.ValueKind != JsonValueKind.Object)
        {
            throw new Exception(
                "La API no devolvió los datos del perfil.");
        }

        string nombre =
            LeerTexto(usuario, "nombre") ?? "";

        NameEntry.Text = nombre;
        EmailEntry.Text =
            LeerTexto(usuario, "email") ?? "";

        PhoneEntry.Text =
            LeerTexto(usuario, "telefono") ?? "";

        RoleLabel.Text =
            "Tipo de cuenta: " +
            (LeerTexto(usuario, "rol") ?? "cliente");

        WelcomeLabel.Text =
            string.IsNullOrWhiteSpace(nombre)
                ? "Mi cuenta"
                : nombre;
    }

    private async Task CargarPerfilAsync()
    {
        if (_ocupado)
            return;

        _ocupado = true;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;
        ErrorLabel.IsVisible = false;
        RetryButton.IsVisible = false;

        SaveButton.IsEnabled = false;
        PasswordButton.IsEnabled = false;

        try
        {
            var respuesta = await EnviarAsync(
                HttpMethod.Get,
                "api/profile/me");

            MostrarPerfil(respuesta);
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
            RetryButton.IsVisible = true;
        }
        finally
        {
            _ocupado = false;
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;

            SaveButton.IsEnabled = !ErrorLabel.IsVisible;
            PasswordButton.IsEnabled = !ErrorLabel.IsVisible;
        }
    }

    private async void OnSaveClicked(
        object? sender,
        EventArgs e)
    {
        if (_ocupado)
            return;

        string nombre = (NameEntry.Text ?? "").Trim();
        string telefono = (PhoneEntry.Text ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 120)
        {
            await DisplayAlertAsync(
                "Nombre inválido",
                "El nombre debe tener entre 2 y 120 caracteres.",
                "Aceptar");
            return;
        }

        if (telefono.Length > 20)
        {
            await DisplayAlertAsync(
                "Teléfono inválido",
                "El teléfono no puede superar 20 caracteres.",
                "Aceptar");
            return;
        }

        _ocupado = true;
        SaveButton.IsEnabled = false;
        SaveButton.Text = "Guardando...";

        try
        {
            var datos = new
            {
                nombre,
                telefono = string.IsNullOrWhiteSpace(telefono)
                    ? null
                    : telefono
            };

            var respuesta = await EnviarAsync(
                HttpMethod.Patch,
                "api/profile/me",
                datos);

            MostrarPerfil(respuesta);

            await DisplayAlertAsync(
                "Perfil actualizado 💗",
                LeerTexto(respuesta, "message")
                    ?? "Tus datos se guardaron correctamente.",
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "No se pudo guardar",
                ex.Message,
                "Aceptar");
        }
        finally
        {
            _ocupado = false;
            SaveButton.IsEnabled = true;
            SaveButton.Text = "Guardar cambios 💗";
        }
    }

    private async void OnChangePasswordClicked(
        object? sender,
        EventArgs e)
    {
        if (_ocupado)
            return;

        string actual = CurrentPasswordEntry.Text ?? "";
        string nueva = NewPasswordEntry.Text ?? "";
        string confirmacion = ConfirmPasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(actual))
        {
            await DisplayAlertAsync(
                "Contraseña",
                "Ingresa tu contraseña actual.",
                "Aceptar");
            return;
        }

        if (nueva.Length < 8 || nueva.Length > 72)
        {
            await DisplayAlertAsync(
                "Contraseña",
                "La nueva contraseña debe tener entre 8 y 72 caracteres.",
                "Aceptar");
            return;
        }

        if (nueva != confirmacion)
        {
            await DisplayAlertAsync(
                "Contraseña",
                "Las contraseñas nuevas no coinciden.",
                "Aceptar");
            return;
        }

        bool confirmar = await DisplayAlertAsync(
            "Cambiar contraseña",
            "¿Deseas actualizar la contraseña de tu cuenta?",
            "Sí, cambiar",
            "Cancelar");

        if (!confirmar)
            return;

        _ocupado = true;
        PasswordButton.IsEnabled = false;
        PasswordButton.Text = "Actualizando...";

        try
        {
            var respuesta = await EnviarAsync(
                HttpMethod.Patch,
                "api/profile/me/password",
                new
                {
                    password_actual = actual,
                    password_nueva = nueva
                });

            CurrentPasswordEntry.Text = "";
            NewPasswordEntry.Text = "";
            ConfirmPasswordEntry.Text = "";

            await DisplayAlertAsync(
                "Contraseña actualizada 💗",
                LeerTexto(respuesta, "message")
                    ?? "Tu contraseña fue actualizada.",
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "No se pudo cambiar",
                ex.Message,
                "Aceptar");
        }
        finally
        {
            _ocupado = false;
            PasswordButton.IsEnabled = true;
            PasswordButton.Text = "Cambiar contraseña";
        }
    }

    private async void OnRetryClicked(
        object? sender,
        EventArgs e)
    {
        await CargarPerfilAsync();
    }

    private async void OnBackClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
