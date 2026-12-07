using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    private const string ClaveCorreo = "glamgo_login_correo";
    private const string ClaveContrasena = "glamgo_login_contrasena";
    private const string ClaveRecordar = "glamgo_login_recordar";

    private bool _cargandoCredenciales;
    private bool _credencialesCargadas;

    private static readonly Color Rosa =
        Color.FromArgb("#C65C88");

    private static readonly Color Gris =
        Color.FromArgb("#786D73");

    private static readonly Color GrisOjo =
        Color.FromArgb("#776A71");

    private static readonly Color BarraInactiva =
        Color.FromArgb("#EADBE1");

    [ObservableProperty]
    private string correo = string.Empty;

    [ObservableProperty]
    private string contrasena = string.Empty;

    [ObservableProperty]
    private bool ocultarContrasena = true;

    [ObservableProperty]
    private bool recordarCorreo;

    [ObservableProperty]
    private bool mostrarError;

    [ObservableProperty]
    private string errorTitulo = string.Empty;

    [ObservableProperty]
    private string errorMensaje = string.Empty;

    [ObservableProperty]
    private bool iniciandoSesion;

    public LoginViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }

    // RECORDAR CREDENCIALES

    public async Task CargarCredencialesGuardadasAsync()
    {
        if (_credencialesCargadas)
            return;

        _cargandoCredenciales = true;

        try
        {
            string? recordar =
                await SecureStorage.Default.GetAsync(
                    ClaveRecordar);

            if (recordar != "true")
            {
                RecordarCorreo = false;
                _credencialesCargadas = true;
                return;
            }

            string? correoGuardado =
                await SecureStorage.Default.GetAsync(
                    ClaveCorreo);

            string? contrasenaGuardada =
                await SecureStorage.Default.GetAsync(
                    ClaveContrasena);

            if (string.IsNullOrWhiteSpace(correoGuardado) ||
                string.IsNullOrEmpty(contrasenaGuardada))
            {
                RecordarCorreo = false;
                _credencialesCargadas = true;
                return;
            }

            Correo = correoGuardado;
            Contrasena = contrasenaGuardada;
            RecordarCorreo = true;

            _credencialesCargadas = true;
        }
        catch (Exception)
        {
            RecordarCorreo = false;
            _credencialesCargadas = true;
        }
        finally
        {
            _cargandoCredenciales = false;
        }
    }

    private async Task GuardarCredencialesAsync(
        string email,
        string password)
    {
        if (RecordarCorreo)
        {
            await SecureStorage.Default.SetAsync(
                ClaveCorreo,
                email);

            await SecureStorage.Default.SetAsync(
                ClaveContrasena,
                password);

            // Se escribe al final para que el indicador
            // solo se active cuando ambos datos estén guardados.
            await SecureStorage.Default.SetAsync(
                ClaveRecordar,
                "true");
        }
        else
        {
            EliminarCredencialesGuardadas();
        }
    }

    private static void EliminarCredencialesGuardadas()
    {
        SecureStorage.Default.Remove(ClaveRecordar);
        SecureStorage.Default.Remove(ClaveCorreo);
        SecureStorage.Default.Remove(ClaveContrasena);
    }

    partial void OnRecordarCorreoChanged(bool value)
    {
        if (_cargandoCredenciales)
            return;

        if (!value)
        {
            try
            {
                EliminarCredencialesGuardadas();
            }
            catch (Exception)
            {
                // No se bloquea la pantalla si falla
                // el almacenamiento del dispositivo.
            }
        }
    }

    // MOSTRAR Y OCULTAR CONTRASEÑA

    public Color ColorOjo =>
        OcultarContrasena ? GrisOjo : Rosa;

    partial void OnOcultarContrasenaChanged(bool value)
    {
        OnPropertyChanged(nameof(ColorOjo));
    }

    // REQUISITOS DE CONTRASEÑA

    private bool[] Requisitos()
    {
        string password = Contrasena ?? string.Empty;

        return new[]
        {
            password.Length >= 6 && password.Length <= 20,
            Regex.IsMatch(password, "[A-Z]"),
            Regex.IsMatch(password, "[a-z]"),
            Regex.IsMatch(password, "[0-9]"),
            Regex.IsMatch(password, @"[^a-zA-Z0-9]")
        };
    }

    public string ContadorRequisitos =>
        $"{Requisitos().Count(x => x)}/5";

    private string TextoRequisito(int indice, string texto)
    {
        return (Requisitos()[indice] ? "✓ " : "○ ") + texto;
    }

    private Color ColorRequisito(int indice)
    {
        return Requisitos()[indice] ? Rosa : Gris;
    }

    private Color ColorBarra(int indice)
    {
        return Requisitos().Count(x => x) >= indice
            ? Rosa
            : BarraInactiva;
    }

    public string TextoLongitud =>
        TextoRequisito(0, "De 6 a 20 caracteres");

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

    public Color ColorBarra1 => ColorBarra(1);
    public Color ColorBarra2 => ColorBarra(2);
    public Color ColorBarra3 => ColorBarra(3);
    public Color ColorBarra4 => ColorBarra(4);
    public Color ColorBarra5 => ColorBarra(5);

    partial void OnContrasenaChanged(string value)
    {
        OnPropertyChanged(nameof(ContadorRequisitos));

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

        OnPropertyChanged(nameof(ColorBarra1));
        OnPropertyChanged(nameof(ColorBarra2));
        OnPropertyChanged(nameof(ColorBarra3));
        OnPropertyChanged(nameof(ColorBarra4));
        OnPropertyChanged(nameof(ColorBarra5));

        MostrarError = false;
    }

    // MENSAJES DE ERROR

    private void EstablecerError(string titulo, string mensaje)
    {
        ErrorTitulo = titulo;
        ErrorMensaje = mensaje;
        MostrarError = true;
    }

    // INICIAR SESIÓN

    [RelayCommand]
    private async Task IniciarSesionAsync()
    {
        if (IniciandoSesion)
            return;

        MostrarError = false;

        string email = Correo?.Trim() ?? string.Empty;
        string password = Contrasena ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            EstablecerError(
                "Campos incompletos",
                "Ingresa tu correo y contraseña.");
            return;
        }

        if (!Regex.IsMatch(
            email,
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            EstablecerError(
                "Correo inválido",
                "Ingresa un correo electrónico válido.");
            return;
        }

        IniciandoSesion = true;

        try
        {
            var resultado =
                await _apiService.IniciarSesionAsync(
                    email,
                    password);

            if (!resultado.Exito)
            {
                EstablecerError(
                    "No se pudo iniciar sesión",
                    resultado.Mensaje);
                return;
            }

            // Guardar solo después de autenticar correctamente.
            try
            {
                await GuardarCredencialesAsync(
                    email,
                    password);
            }
            catch (Exception)
            {
                // El inicio de sesión debe continuar aunque
                // el almacenamiento seguro no esté disponible.
            }

            await Shell.Current.GoToAsync(
                nameof(HomePage));
        }
        catch (Exception)
        {
            EstablecerError(
                "Error de conexión",
                "No fue posible iniciar sesión. " +
                "Revisa tu conexión e inténtalo de nuevo.");
        }
        finally
        {
            IniciandoSesion = false;
        }
    }

    // COMANDOS DE NAVEGACIÓN

    [RelayCommand]
    private void AlternarContrasena()
    {
        OcultarContrasena = !OcultarContrasena;
    }

    [RelayCommand]
    private async Task RegistroAsync()
    {
        await Shell.Current.GoToAsync(
            nameof(RegisterPage));
    }

    [RelayCommand]
    private async Task RecuperarContrasenaAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(ForgotPasswordPage));
        }
        catch (Exception)
        {
            EstablecerError(
                "Recuperar contraseña",
                "No se pudo abrir la pantalla de recuperación.");
        }
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
