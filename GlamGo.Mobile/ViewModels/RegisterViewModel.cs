using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace GlamGo.Mobile.ViewModels;

public partial class RegisterViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    private static readonly Color Verde = Color.FromArgb("#27835C");
    private static readonly Color Gris = Color.FromArgb("#786D73");
    private static readonly Color FondoVerde = Color.FromArgb("#EAF7EF");
    private static readonly Color FondoNormal = Color.FromArgb("#FFF9FB");
    private static readonly Color BarraInactiva = Color.FromArgb("#EADBE1");
    private static readonly Color Rosa = Color.FromArgb("#AE5078");

    [ObservableProperty]
    private string nombre = string.Empty;

    [ObservableProperty]
    private string correo = string.Empty;

    [ObservableProperty]
    private string telefono = string.Empty;

    [ObservableProperty]
    private string contrasena = string.Empty;

    [ObservableProperty]
    private string confirmarContrasena = string.Empty;

    [ObservableProperty]
    private bool ocultarContrasena = true;

    [ObservableProperty]
    private bool mostrarError;

    [ObservableProperty]
    private string errorTitulo = string.Empty;

    [ObservableProperty]
    private string errorMensaje = string.Empty;

    [ObservableProperty]
    private bool mostrarExito;

    [ObservableProperty]
    private string mensajeExito = string.Empty;

    [ObservableProperty]
    private bool registrando;

    public RegisterViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }

    public Color ColorOjo =>
        OcultarContrasena
            ? Color.FromArgb("#776A71")
            : Color.FromArgb("#C65C88");

    private bool[] ObtenerRequisitos()
    {
        string password = Contrasena ?? string.Empty;

        return new[]
        {
            password.Length >= 8 && password.Length <= 20,
            Regex.IsMatch(password, "[A-Z]"),
            Regex.IsMatch(password, "[a-z]"),
            Regex.IsMatch(password, "[0-9]"),
            Regex.IsMatch(password, @"[^a-zA-Z0-9]")
        };
    }

    private int TotalRequisitos =>
        ObtenerRequisitos().Count(x => x);

    public string ContadorRequisitos =>
        $"{TotalRequisitos}/5";

    public Color ColorContador =>
        TotalRequisitos == 5 ? Verde : Rosa;

    private string TextoRequisito(int indice, string texto)
    {
        return (ObtenerRequisitos()[indice] ? "✓ " : "○ ") + texto;
    }

    private Color ColorRequisito(int indice)
    {
        return ObtenerRequisitos()[indice] ? Verde : Gris;
    }

    private Color FondoRequisito(int indice)
    {
        return ObtenerRequisitos()[indice]
            ? FondoVerde
            : FondoNormal;
    }

    private Color ColorBarra(int numero)
    {
        return TotalRequisitos >= numero
            ? Verde
            : BarraInactiva;
    }

    public string TextoLongitud =>
        TextoRequisito(0, "De 8 a 20 caracteres");

    public string TextoMayuscula =>
        TextoRequisito(1, "Una mayúscula");

    public string TextoMinuscula =>
        TextoRequisito(2, "Una minúscula");

    public string TextoNumero =>
        TextoRequisito(3, "Un número");

    public string TextoEspecial =>
        TextoRequisito(4, "Un carácter especial");

    public Color ColorLongitud => ColorRequisito(0);
    public Color ColorMayuscula => ColorRequisito(1);
    public Color ColorMinuscula => ColorRequisito(2);
    public Color ColorNumero => ColorRequisito(3);
    public Color ColorEspecial => ColorRequisito(4);

    public Color FondoLongitud => FondoRequisito(0);
    public Color FondoMayuscula => FondoRequisito(1);
    public Color FondoMinuscula => FondoRequisito(2);
    public Color FondoNumero => FondoRequisito(3);
    public Color FondoEspecial => FondoRequisito(4);

    public Color ColorBarra1 => ColorBarra(1);
    public Color ColorBarra2 => ColorBarra(2);
    public Color ColorBarra3 => ColorBarra(3);
    public Color ColorBarra4 => ColorBarra(4);
    public Color ColorBarra5 => ColorBarra(5);

    partial void OnContrasenaChanged(string value)
    {
        ActualizarIndicadores();
        MostrarError = false;
    }

    partial void OnOcultarContrasenaChanged(bool value)
    {
        OnPropertyChanged(nameof(ColorOjo));
    }

    private void ActualizarIndicadores()
    {
        OnPropertyChanged(nameof(ContadorRequisitos));
        OnPropertyChanged(nameof(ColorContador));

        OnPropertyChanged(nameof(TextoLongitud));
        OnPropertyChanged(nameof(TextoMayuscula));
        OnPropertyChanged(nameof(TextoMinuscula));
        OnPropertyChanged(nameof(TextoNumero));
        OnPropertyChanged(nameof(TextoEspecial));

        OnPropertyChanged(nameof(ColorLongitud));
        OnPropertyChanged(nameof(ColorMayuscula));
        OnPropertyChanged(nameof(ColorMinuscula));
        OnPropertyChanged(nameof(ColorNumero));
        OnPropertyChanged(nameof(ColorEspecial));

        OnPropertyChanged(nameof(FondoLongitud));
        OnPropertyChanged(nameof(FondoMayuscula));
        OnPropertyChanged(nameof(FondoMinuscula));
        OnPropertyChanged(nameof(FondoNumero));
        OnPropertyChanged(nameof(FondoEspecial));

        OnPropertyChanged(nameof(ColorBarra1));
        OnPropertyChanged(nameof(ColorBarra2));
        OnPropertyChanged(nameof(ColorBarra3));
        OnPropertyChanged(nameof(ColorBarra4));
        OnPropertyChanged(nameof(ColorBarra5));
    }

    private void EstablecerError(string titulo, string mensaje)
    {
        MostrarExito = false;
        ErrorTitulo = titulo;
        ErrorMensaje = mensaje;
        MostrarError = true;
    }

    [RelayCommand]
    private void AlternarContrasena()
    {
        OcultarContrasena = !OcultarContrasena;
    }

    [RelayCommand]
    private async Task IrALoginAsync()
    {
        await Shell.Current.GoToAsync(nameof(LoginPage));
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task CrearCuentaAsync()
    {
        if (Registrando)
            return;

        MostrarError = false;
        MostrarExito = false;

        string nombreLimpio = Nombre?.Trim() ?? "";
        string correoLimpio = Correo?.Trim() ?? "";
        string telefonoLimpio = Telefono?.Trim() ?? "";
        string password = Contrasena ?? "";
        string confirmar = ConfirmarContrasena ?? "";

        if (string.IsNullOrWhiteSpace(nombreLimpio) ||
            string.IsNullOrWhiteSpace(correoLimpio) ||
            string.IsNullOrWhiteSpace(telefonoLimpio) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(confirmar))
        {
            EstablecerError(
                "Campos incompletos",
                "Por favor, completa todos los campos.");
            return;
        }

        if (!Regex.IsMatch(
            correoLimpio,
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            EstablecerError(
                "Correo inválido",
                "Ingresa un correo electrónico válido.");
            return;
        }

        if (password.Length < 8 || password.Length > 20)
        {
            EstablecerError(
                "Contraseña inválida",
                "La contraseña debe tener entre 8 y 20 caracteres.");
            return;
        }

        if (TotalRequisitos != 5)
        {
            EstablecerError(
                "Contraseña insegura",
                "Incluye una mayúscula, una minúscula, " +
                "un número y un carácter especial.");
            return;
        }

        if (password != confirmar)
        {
            EstablecerError(
                "Contraseñas diferentes",
                "Las contraseñas no coinciden. Inténtalo de nuevo.");
            return;
        }

        Registrando = true;

        try
        {
            var resultado =
                await _apiService.RegistrarUsuarioAsync(
                    nombreLimpio,
                    correoLimpio,
                    telefonoLimpio,
                    password);

            if (resultado.Exito)
            {
                MensajeExito = resultado.Mensaje;

                Nombre = string.Empty;
                Correo = string.Empty;
                Telefono = string.Empty;
                Contrasena = string.Empty;
                ConfirmarContrasena = string.Empty;

                MostrarExito = true;
            }
            else
            {
                EstablecerError(
                    "No se pudo crear la cuenta",
                    resultado.Mensaje);
            }
        }
        catch (Exception)
        {
            EstablecerError(
                "Error de conexión",
                "No se pudo completar el registro. " +
                "Verifica tu conexión e inténtalo de nuevo.");
        }
        finally
        {
            Registrando = false;
        }
    }
}
