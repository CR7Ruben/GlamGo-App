using GlamGo.Mobile.Services;
using System.Linq;
using System.Text.RegularExpressions;

namespace GlamGo.Mobile;

public partial class RegisterPage : ContentPage
{
    private readonly ApiService _apiService = new();

    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void OnCrearCuentaClicked(
        object? sender, EventArgs e)
    {
        ErrorAlert.IsVisible = false;
        SuccessAlert.IsVisible = false;

        string nombre = NombreEntry.Text?.Trim() ?? "";
        string correo = CorreoEntry.Text?.Trim() ?? "";
        string telefono = TelefonoEntry.Text?.Trim() ?? "";
        string contrasena = ContrasenaEntry.Text ?? "";
        string confirmar = ConfirmarContrasenaEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(nombre) ||
            string.IsNullOrWhiteSpace(correo) ||
            string.IsNullOrWhiteSpace(telefono) ||
            string.IsNullOrWhiteSpace(contrasena) ||
            string.IsNullOrWhiteSpace(confirmar))
        {
            MostrarError(
                "Campos incompletos",
                "Por favor, completa todos los campos.");
            return;
        }

        if (!Regex.IsMatch(
            correo,
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            MostrarError(
                "Correo inválido",
                "Ingresa un correo electrónico válido.");
            return;
        }

        if (contrasena.Length < 8 || contrasena.Length > 20)
        {
            MostrarError(
                "Contraseña inválida",
                "La contraseña debe tener entre 8 y 20 caracteres.");
            return;
        }

        if (!Regex.IsMatch(contrasena, "[A-Z]") ||
            !Regex.IsMatch(contrasena, "[a-z]") ||
            !Regex.IsMatch(contrasena, "[0-9]") ||
            !Regex.IsMatch(contrasena, @"[^a-zA-Z0-9]"))
        {
            MostrarError(
                "Contraseña insegura",
                "Incluye una mayúscula, una minúscula, un número y un carácter especial.");
            return;
        }

        if (contrasena != confirmar)
        {
            MostrarError(
                "Contraseñas diferentes",
                "Las contraseñas no coinciden. Inténtalo de nuevo.");
            return;
        }

        CrearCuentaButton.IsEnabled = false;

        try
        {
            var resultado = await _apiService.RegistrarUsuarioAsync(
                nombre,
                correo,
                telefono,
                contrasena);

            if (resultado.Exito)
            {
                SuccessMensaje.Text = resultado.Mensaje;
                SuccessAlert.IsVisible = true;

                // Limpiar campos después del registro
                NombreEntry.Text = "";
                CorreoEntry.Text = "";
                TelefonoEntry.Text = "";
                ContrasenaEntry.Text = "";
                ConfirmarContrasenaEntry.Text = "";
            }
            else
            {
                MostrarError(
                    "No se pudo crear la cuenta",
                    resultado.Mensaje);
            }
        }
        finally
        {
            CrearCuentaButton.IsEnabled = true;
        }
    }

    private void MostrarError(
        string titulo,
        string mensaje)
    {
        SuccessAlert.IsVisible = false;
        ErrorTitulo.Text = titulo;
        ErrorMensaje.Text = mensaje;
        ErrorAlert.IsVisible = true;
    }

    private void OnMostrarContrasenaTapped(
        object? sender, TappedEventArgs e)
    {
        ContrasenaEntry.IsPassword =
            !ContrasenaEntry.IsPassword;

        OjoIcono.Stroke = ContrasenaEntry.IsPassword
            ? Color.FromArgb("#776A71")
            : Color.FromArgb("#C65C88");
    }

    private async void OnLoginTapped(
        object? sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(LoginPage));
    }

    private async void OnVolverClicked(
        object? sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void OnContrasenaChanged(
        object? sender, TextChangedEventArgs e)
    {
        string password = e.NewTextValue ?? "";

        bool[] requisitos =
        {
            password.Length >= 8 && password.Length <= 20,
            Regex.IsMatch(password, "[A-Z]"),
            Regex.IsMatch(password, "[a-z]"),
            Regex.IsMatch(password, "[0-9]"),
            Regex.IsMatch(password, @"[^a-zA-Z0-9]")
        };

        int total = requisitos.Count(x => x);

        ContadorLabel.Text = $"{total}/5";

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
            "De 8 a 20 caracteres",
            "Una mayúscula",
            "Una minúscula",
            "Un número",
            "Un carácter especial"
        };

        for (int i = 0; i < requisitos.Length; i++)
        {
            etiquetas[i].Text =
                (requisitos[i] ? "✓ " : "○ ") +
                textos[i];

            etiquetas[i].TextColor = requisitos[i]
                ? Color.FromArgb("#27835C")
                : Color.FromArgb("#786D73");

            etiquetas[i].BackgroundColor = requisitos[i]
                ? Color.FromArgb("#EAF7EF")
                : Color.FromArgb("#FFF9FB");
        }

        BoxView[] barras =
        {
            Barra1, Barra2, Barra3, Barra4, Barra5
        };

        for (int i = 0; i < barras.Length; i++)
        {
            barras[i].Color = i < total
                ? Color.FromArgb("#27835C")
                : Color.FromArgb("#EADBE1");
        }

        ContadorLabel.TextColor = total == 5
            ? Color.FromArgb("#27835C")
            : Color.FromArgb("#AE5078");
    }
}