using System;
using System.Linq;
using System.Text.RegularExpressions;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class LoginPage : ContentPage
{
    private readonly ApiService _apiService = new();

    private bool _iniciandoSesion = false;

    public LoginPage()
    {
        InitializeComponent();
    }

    // ==========================================
    // INICIAR SESIÓN
    // ==========================================
    private async void OnLoginClicked(
        object? sender,
        EventArgs e)
    {
        // Evitar múltiples solicitudes simultáneas
        if (_iniciandoSesion)
            return;

        ErrorAlert.IsVisible = false;

        string correo =
            CorreoEntry.Text?.Trim() ?? "";

        string contrasena =
            ContrasenaEntry.Text ?? "";

        // Validar campos vacíos
        if (string.IsNullOrWhiteSpace(correo) ||
            string.IsNullOrWhiteSpace(contrasena))
        {
            MostrarError(
                "Campos incompletos",
                "Ingresa tu correo y contraseña.");

            return;
        }

        // Validar formato del correo
        if (!Regex.IsMatch(
            correo,
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            MostrarError(
                "Correo inválido",
                "Ingresa un correo electrónico válido.");

            return;
        }

        _iniciandoSesion = true;

        try
        {
            // Consultar la API real de GlamGo
            var resultado =
                await _apiService.IniciarSesionAsync(
                    correo,
                    contrasena);

            if (!resultado.Exito)
            {
                MostrarError(
                    "No se pudo iniciar sesión",
                    resultado.Mensaje);

                return;
            }

            // Navegar solo si el login fue exitoso
            await Shell.Current.GoToAsync(
                nameof(HomePage));
        }
        catch (Exception ex)
        {
            MostrarError(
                "Error de conexión",
                "No fue posible iniciar sesión. " +
                ex.Message);
        }
        finally
        {
            _iniciandoSesion = false;
        }
    }

    // ==========================================
    // MOSTRAR MENSAJES DE ERROR
    // ==========================================
    private void MostrarError(
        string titulo,
        string mensaje)
    {
        ErrorTitulo.Text = titulo;
        ErrorMensaje.Text = mensaje;
        ErrorAlert.IsVisible = true;
    }

    // ==========================================
    // MOSTRAR / OCULTAR CONTRASEÑA
    // ==========================================
    private void OnMostrarContrasenaTapped(
        object? sender,
        TappedEventArgs e)
    {
        ContrasenaEntry.IsPassword =
            !ContrasenaEntry.IsPassword;

        OjoIcono.Stroke =
            ContrasenaEntry.IsPassword
                ? Color.FromArgb("#776A71")
                : Color.FromArgb("#C65C88");
    }

    // ==========================================
    // IR A REGISTRO
    // ==========================================
    private async void OnRegistroTapped(
        object? sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(RegisterPage));
    }

    // ==========================================
    // RECUPERAR CONTRASEÑA
    // ==========================================
    private async void OnForgotPasswordTapped(
        object? sender,
        TappedEventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(ForgotPasswordPage));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Recuperar contraseña",
                "No se pudo abrir la pantalla " +
                "de recuperación: " + ex.Message,
                "Aceptar");
        }
    }

    // ==========================================
    // VOLVER
    // ==========================================
    private async void OnVolverClicked(
        object? sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    // ==========================================
    // VALIDAR REQUISITOS DE CONTRASEÑA
    // ==========================================
    private void OnContrasenaChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        string password =
            e.NewTextValue ?? "";

        // Verificar los cinco requisitos
        bool longitud =
            password.Length >= 6 &&
            password.Length <= 20;

        bool mayuscula =
            Regex.IsMatch(
                password,
                "[A-Z]");

        bool minuscula =
            Regex.IsMatch(
                password,
                "[a-z]");

        bool numero =
            Regex.IsMatch(
                password,
                "[0-9]");

        bool especial =
            Regex.IsMatch(
                password,
                @"[^a-zA-Z0-9]");

        bool[] requisitos =
        {
            longitud,
            mayuscula,
            minuscula,
            numero,
            especial
        };

        int total =
            requisitos.Count(x => x);

        // Actualizar contador
        ContadorLabel.Text =
            $"{total}/5";

        Label[] etiquetas =
        {
            ReqLongitud,
            ReqMayuscula,
            ReqMinuscula,
            ReqNumero,
            ReqEspecial
        };

        string[] textos =
        {
            "De 6 a 20 caracteres",
            "Una mayúscula",
            "Una minúscula",
            "Un número",
            "Un carácter especial"
        };

        // Actualizar cada requisito
        for (int i = 0;
             i < requisitos.Length;
             i++)
        {
            etiquetas[i].Text =
                (requisitos[i] ? "✓ " : "○ ") +
                textos[i];

            etiquetas[i].TextColor =
                requisitos[i]
                    ? Color.FromArgb("#B94B7F")
                    : Color.FromArgb("#786D73");
        }

        // Actualizar barras de progreso
        BoxView[] barras =
        {
            Barra1,
            Barra2,
            Barra3,
            Barra4,
            Barra5
        };

        for (int i = 0;
             i < barras.Length;
             i++)
        {
            barras[i].Color =
                i < total
                    ? Color.FromArgb("#C65C88")
                    : Color.FromArgb("#EADBE1");
        }

        // Ocultar errores anteriores
        // cuando el usuario modifica la contraseña
        if (ErrorAlert.IsVisible)
        {
            ErrorAlert.IsVisible = false;
        }
    }
}
