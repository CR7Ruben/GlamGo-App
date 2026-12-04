using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.ViewModels;

public partial class ProfileViewModel : ObservableObject
{
    private readonly HttpClient _http;

    private bool _ocupado;

    [ObservableProperty]
    private string nombre = "";

    [ObservableProperty]
    private string correo = "";

    [ObservableProperty]
    private string telefono = "";

    [ObservableProperty]
    private string tipoCuenta = "";

    [ObservableProperty]
    private string bienvenida = "Mi cuenta";

    [ObservableProperty]
    private string contrasenaActual = "";

    [ObservableProperty]
    private string contrasenaNueva = "";

    [ObservableProperty]
    private string confirmarContrasena = "";

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool mostrarError;

    [ObservableProperty]
    private string mensajeError = "";

    [ObservableProperty]
    private bool puedeGuardar = true;

    [ObservableProperty]
    private bool puedeCambiarContrasena = true;

    [ObservableProperty]
    private string textoGuardar = "Guardar cambios 💗";

    [ObservableProperty]
    private string textoCambiarContrasena = "Cambiar contraseña";

    public ProfileViewModel(HttpClient http)
    {
        _http = http;
    }

    // =========================================
    // OBTENER TOKEN
    // =========================================

    private static async Task<string> ObtenerTokenAsync()
    {
        string? token =
            await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new Exception(
                "Tu sesión no está disponible. Inicia sesión nuevamente.");
        }

        return token;
    }

    // =========================================
    // ENVIAR SOLICITUDES A LA API
    // =========================================

    private async Task<JsonElement> EnviarAsync(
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
        {
            solicitud.Content = JsonContent.Create(datos);
        }

        using var respuesta =
            await _http.SendAsync(solicitud);

        string contenido =
            await respuesta.Content.ReadAsStringAsync();

        using var documento =
            JsonDocument.Parse(contenido);

        var raiz = documento.RootElement;

        string mensaje =
            LeerTexto(raiz, "message") ??
            $"Error HTTP {(int)respuesta.StatusCode}";

        if (!respuesta.IsSuccessStatusCode ||
            (raiz.TryGetProperty("success", out var success) &&
             success.ValueKind == JsonValueKind.False))
        {
            throw new Exception(mensaje);
        }

        return raiz.Clone();
    }

    // =========================================
    // MOSTRAR DATOS DEL PERFIL
    // =========================================

    private void MostrarPerfil(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("data", out var usuario) ||
            usuario.ValueKind != JsonValueKind.Object)
        {
            throw new Exception(
                "La API no devolvió los datos del perfil.");
        }

        Nombre = LeerTexto(usuario, "nombre") ?? "";

        Correo = LeerTexto(usuario, "email") ?? "";

        Telefono = LeerTexto(usuario, "telefono") ?? "";

        TipoCuenta =
            "Tipo de cuenta: " +
            (LeerTexto(usuario, "rol") ?? "cliente");

        Bienvenida = string.IsNullOrWhiteSpace(Nombre)
            ? "Mi cuenta"
            : Nombre;
    }

    // =========================================
    // CARGAR PERFIL
    // =========================================

    [RelayCommand]
    public async Task CargarPerfilAsync()
    {
        if (_ocupado)
            return;

        _ocupado = true;

        IsLoading = true;
        MostrarError = false;
        MensajeError = "";

        PuedeGuardar = false;
        PuedeCambiarContrasena = false;

        try
        {
            var respuesta = await EnviarAsync(
                HttpMethod.Get,
                "api/profile/me");

            MostrarPerfil(respuesta);
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
            MostrarError = true;
        }
        finally
        {
            _ocupado = false;

            IsLoading = false;

            PuedeGuardar = !MostrarError;
            PuedeCambiarContrasena = !MostrarError;
        }
    }

    // =========================================
    // GUARDAR CAMBIOS
    // =========================================

    [RelayCommand]
    private async Task GuardarCambiosAsync()
    {
        if (_ocupado || !PuedeGuardar)
            return;

        string nombreLimpio = (Nombre ?? "").Trim();
        string telefonoLimpio = (Telefono ?? "").Trim();

        if (nombreLimpio.Length < 2 ||
            nombreLimpio.Length > 120)
        {
            await MostrarAlertaAsync(
                "Nombre inválido",
                "El nombre debe tener entre 2 y 120 caracteres.");
            return;
        }

        if (telefonoLimpio.Length > 20)
        {
            await MostrarAlertaAsync(
                "Teléfono inválido",
                "El teléfono no puede superar 20 caracteres.");
            return;
        }

        _ocupado = true;

        PuedeGuardar = false;
        PuedeCambiarContrasena = false;
        TextoGuardar = "Guardando...";

        try
        {
            var datos = new
            {
                nombre = nombreLimpio,
                telefono = string.IsNullOrWhiteSpace(telefonoLimpio)
                    ? null
                    : telefonoLimpio
            };

            var respuesta = await EnviarAsync(
                HttpMethod.Patch,
                "api/profile/me",
                datos);

            MostrarPerfil(respuesta);

            await MostrarAlertaAsync(
                "Perfil actualizado 💗",
                LeerTexto(respuesta, "message")
                    ?? "Tus datos se guardaron correctamente.");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "No se pudo guardar",
                ex.Message);
        }
        finally
        {
            _ocupado = false;

            PuedeGuardar = true;
            PuedeCambiarContrasena = true;
            TextoGuardar = "Guardar cambios 💗";
        }
    }

    // =========================================
    // CAMBIAR CONTRASEÑA
    // =========================================

    [RelayCommand]
    private async Task CambiarContrasenaAsync()
    {
        if (_ocupado || !PuedeCambiarContrasena)
            return;

        string actual = ContrasenaActual ?? "";
        string nueva = ContrasenaNueva ?? "";
        string confirmacion = ConfirmarContrasena ?? "";

        if (string.IsNullOrWhiteSpace(actual))
        {
            await MostrarAlertaAsync(
                "Contraseña",
                "Ingresa tu contraseña actual.");
            return;
        }

        if (nueva.Length < 8 || nueva.Length > 72)
        {
            await MostrarAlertaAsync(
                "Contraseña",
                "La nueva contraseña debe tener entre 8 y 72 caracteres.");
            return;
        }

        if (nueva != confirmacion)
        {
            await MostrarAlertaAsync(
                "Contraseña",
                "Las contraseñas nuevas no coinciden.");
            return;
        }

        bool confirmar = await MostrarConfirmacionAsync(
            "Cambiar contraseña",
            "¿Deseas actualizar la contraseña de tu cuenta?",
            "Sí, cambiar",
            "Cancelar");

        if (!confirmar)
            return;

        _ocupado = true;

        PuedeGuardar = false;
        PuedeCambiarContrasena = false;
        TextoCambiarContrasena = "Actualizando...";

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

            ContrasenaActual = "";
            ContrasenaNueva = "";
            ConfirmarContrasena = "";

            await MostrarAlertaAsync(
                "Contraseña actualizada 💗",
                LeerTexto(respuesta, "message")
                    ?? "Tu contraseña fue actualizada.");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "No se pudo cambiar",
                ex.Message);
        }
        finally
        {
            _ocupado = false;

            PuedeGuardar = true;
            PuedeCambiarContrasena = true;
            TextoCambiarContrasena = "Cambiar contraseña";
        }
    }

    // =========================================
    // VOLVER
    // =========================================

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    // =========================================
    // UTILIDADES
    // =========================================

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

    private static Task<bool> MostrarConfirmacionAsync(
        string titulo,
        string mensaje,
        string aceptar,
        string cancelar)
    {
        var pagina = Shell.Current?.CurrentPage;

        if (pagina == null)
            return Task.FromResult(false);

        return pagina.DisplayAlertAsync(
            titulo,
            mensaje,
            aceptar,
            cancelar);
    }
}
