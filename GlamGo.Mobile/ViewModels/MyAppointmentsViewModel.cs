using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.ViewModels;

public partial class MyAppointmentsViewModel : ObservableObject
{
    private const int CitasPorPagina = 5;

    private readonly HttpClient _http;

    private List<CitaCliente> _todasLasCitas = new();

    private int _paginaProximas = 1;
    private int _paginaHistorial = 1;

    private bool _cargando;
    private bool _cancelando;
    private bool _procesandoPago;

    public ObservableCollection<CitaCliente> CitasProximas { get; } = new();
    public ObservableCollection<CitaCliente> CitasHistorial { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarProximas))]
    [NotifyPropertyChangedFor(nameof(ColorFondoProximas))]
    [NotifyPropertyChangedFor(nameof(ColorTextoProximas))]
    [NotifyPropertyChangedFor(nameof(ColorFondoHistorial))]
    [NotifyPropertyChangedFor(nameof(ColorTextoHistorial))]
    private bool mostrarHistorial;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool isRefreshing;

    [ObservableProperty]
    private bool mostrarError;

    [ObservableProperty]
    private string mensajeError = "";

    [ObservableProperty]
    private bool mostrarVacioProximas;

    [ObservableProperty]
    private bool mostrarVacioHistorial;

    [ObservableProperty]
    private bool mostrarPaginacion;

    [ObservableProperty]
    private string informacionPagina = "";

    [ObservableProperty]
    private bool puedeAnterior;

    [ObservableProperty]
    private bool puedeSiguiente;

    public bool MostrarProximas => !MostrarHistorial;

    public Color ColorFondoProximas =>
        MostrarHistorial
            ? Color.FromArgb("#FFF0F5")
            : Color.FromArgb("#D85C89");

    public Color ColorTextoProximas =>
        MostrarHistorial
            ? Color.FromArgb("#D85C89")
            : Colors.White;

    public Color ColorFondoHistorial =>
        MostrarHistorial
            ? Color.FromArgb("#D85C89")
            : Color.FromArgb("#FFF0F5");

    public Color ColorTextoHistorial =>
        MostrarHistorial
            ? Colors.White
            : Color.FromArgb("#D85C89");

    public MyAppointmentsViewModel(HttpClient http)
    {
        _http = http;
    }

    // =========================================
    // CONSULTAR CITAS
    // =========================================

    [RelayCommand]
    public async Task CargarCitasAsync()
    {
        if (_cargando || _cancelando)
        {
            IsRefreshing = false;
            return;
        }

        _cargando = true;
        IsLoading = true;
        MostrarError = false;
        MensajeError = "";

        try
        {
            string token = await ObtenerTokenAsync();

            using var solicitud = new HttpRequestMessage(
                HttpMethod.Get,
                "api/appointments/my");

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var respuesta = await _http.SendAsync(solicitud);

            string contenido =
                await respuesta.Content.ReadAsStringAsync();

            using var documento = JsonDocument.Parse(contenido);

            var raiz = documento.RootElement;

            if (!respuesta.IsSuccessStatusCode ||
                (raiz.TryGetProperty("success", out var exito) &&
                 exito.ValueKind == JsonValueKind.False))
            {
                throw new Exception(
                    LeerTexto(raiz, "message") ??
                    $"Error HTTP {(int)respuesta.StatusCode}");
            }

            if (!raiz.TryGetProperty("data", out var datos) ||
                datos.ValueKind != JsonValueKind.Array)
            {
                throw new Exception(
                    "El servidor no devolvió una lista de citas válida.");
            }

            var citas = new List<CitaCliente>();

            foreach (var item in datos.EnumerateArray())
                citas.Add(ConvertirCita(item));

            _todasLasCitas = citas;

            MostrarPaginaActual();
        }
        catch (Exception ex)
        {
            _todasLasCitas.Clear();
            CitasProximas.Clear();
            CitasHistorial.Clear();

            MostrarVacioProximas = false;
            MostrarVacioHistorial = false;
            MostrarPaginacion = false;

            MensajeError = ex.Message;
            MostrarError = true;
        }
        finally
        {
            _cargando = false;
            IsLoading = false;
            IsRefreshing = false;
        }
    }

    private static async Task<string> ObtenerTokenAsync()
    {
        string? token =
            await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new Exception(
                "Debes iniciar sesión para consultar tus citas.");

        return token;
    }

    private static CitaCliente ConvertirCita(JsonElement item)
    {
        DateTimeOffset? inicio = null;

        string? fechaTexto = LeerTexto(item, "inicio");

        if (!string.IsNullOrWhiteSpace(fechaTexto) &&
            DateTimeOffset.TryParse(
                fechaTexto,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fecha))
        {
            inicio = fecha;
        }

        return new CitaCliente
        {
            Id = LeerEntero(item, "id"),
            Negocio = LeerTexto(item, "negocio_nombre")
                      ?? "Salón de belleza",
            Servicio = LeerTexto(item, "servicio_nombre")
                       ?? "Servicio de belleza",
            Estilista = LeerTexto(item, "estilista_nombre")
                        ?? "Sin estilista asignada",
            Estado = LeerTexto(item, "estado")
                     ?? "desconocido",
            EstadoPago = LeerTexto(item, "estado_pago")
                         ?? "desconocido",
            Inicio = inicio,
            Precio = LeerDecimal(item, "precio_snapshot")
        };
    }

    // =========================================
    // FILTRAR Y PAGINAR
    // =========================================

    private void MostrarPaginaActual()
    {
        var ahora = DateTimeOffset.UtcNow;

        var citas = MostrarHistorial
            ? _todasLasCitas
                .Where(c =>
                    !c.Inicio.HasValue ||
                    c.Inicio.Value <= ahora ||
                    !c.EsActiva)
                .OrderByDescending(c => c.Inicio)
                .ToList()
            : _todasLasCitas
                .Where(c =>
                    c.Inicio.HasValue &&
                    c.Inicio.Value > ahora &&
                    c.EsActiva)
                .OrderBy(c => c.Inicio)
                .ToList();

        int totalPaginas = Math.Max(
            1,
            (int)Math.Ceiling(citas.Count / (double)CitasPorPagina));

        int paginaActual = MostrarHistorial
            ? _paginaHistorial
            : _paginaProximas;

        paginaActual = Math.Clamp(
            paginaActual, 1, totalPaginas);

        if (MostrarHistorial)
            _paginaHistorial = paginaActual;
        else
            _paginaProximas = paginaActual;

        var citasPagina = citas
            .Skip((paginaActual - 1) * CitasPorPagina)
            .Take(CitasPorPagina)
            .ToList();

        var coleccion = MostrarHistorial
            ? CitasHistorial
            : CitasProximas;

        coleccion.Clear();

        foreach (var cita in citasPagina)
            coleccion.Add(cita);

        MostrarVacioProximas =
            !MostrarHistorial && citas.Count == 0;

        MostrarVacioHistorial =
            MostrarHistorial && citas.Count == 0;

        MostrarPaginacion = totalPaginas > 1;

        InformacionPagina =
            $"Página {paginaActual} de {totalPaginas} · {citas.Count} citas";

        PuedeAnterior = paginaActual > 1;
        PuedeSiguiente = paginaActual < totalPaginas;
    }

    [RelayCommand]
    private void VerProximas()
    {
        MostrarHistorial = false;
        MostrarPaginaActual();
    }

    [RelayCommand]
    private void VerHistorial()
    {
        MostrarHistorial = true;
        MostrarPaginaActual();
    }

    [RelayCommand]
    private void PaginaAnterior()
    {
        if (!PuedeAnterior)
            return;

        if (MostrarHistorial)
            _paginaHistorial--;
        else
            _paginaProximas--;

        MostrarPaginaActual();
    }

    [RelayCommand]
    private void PaginaSiguiente()
    {
        if (!PuedeSiguiente)
            return;

        if (MostrarHistorial)
            _paginaHistorial++;
        else
            _paginaProximas++;

        MostrarPaginaActual();
    }

    // =========================================
    // PAGAR CITA CON STRIPE
    // =========================================

    [RelayCommand]
    private async Task PagarCitaAsync(CitaCliente? cita)
    {
        if (cita == null ||
            !cita.PuedePagar ||
            _procesandoPago ||
            _cancelando)
            return;

        _procesandoPago = true;

        try
        {
            string token = await ObtenerTokenAsync();

            string url = await PagoService.ObtenerUrlCheckoutAsync(
                cita.Id, token);

            await Browser.Default.OpenAsync(
                url, BrowserLaunchMode.SystemPreferred);

            await MostrarAlertaAsync(
                "Completa tu pago 💗",
                "Cuando termines en el navegador, regresa a GlamGo y toca \"Ya pagué\".");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "No se pudo abrir el pago",
                ex.Message);
        }
        finally
        {
            _procesandoPago = false;
        }
    }

    // =========================================
    // VERIFICAR PAGO
    // =========================================

    [RelayCommand]
    private async Task VerificarPagoAsync(CitaCliente? cita)
    {
        if (cita == null ||
            !cita.PuedePagar ||
            _procesandoPago ||
            _cancelando)
            return;

        _procesandoPago = true;

        try
        {
            string token = await ObtenerTokenAsync();

            string? estado = await PagoService.VerificarPagoAsync(
                cita.Id, token);

            if (string.Equals(
                estado,
                "pagado",
                StringComparison.OrdinalIgnoreCase))
            {
                await MostrarAlertaAsync(
                    "Pago confirmado 💗",
                    "Tu cita ya está pagada.");
            }
            else
            {
                await MostrarAlertaAsync(
                    "Pago pendiente",
                    "Todavía no recibimos la confirmación del pago. " +
                    "Si ya pagaste, espera un momento y vuelve a tocar \"Ya pagué\".");
            }
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync("Pago", ex.Message);
        }
        finally
        {
            _procesandoPago = false;
            await CargarCitasAsync();
        }
    }

    // =========================================
    // CANCELAR CITA
    // =========================================

    [RelayCommand]
    private async Task CancelarCitaAsync(CitaCliente? cita)
    {
        if (cita == null ||
            !cita.PuedeCancelar ||
            _cancelando ||
            _cargando ||
            _procesandoPago)
            return;

        bool confirmar = await MostrarConfirmacionAsync(
            "Cancelar cita 💗",
            $"¿Deseas cancelar tu cita de {cita.Servicio} " +
            $"en {cita.Negocio}?\n\n" +
            "Si realizaste un pago, el reembolso " +
            "dependerá de las condiciones aplicables.",
            "Sí, cancelar",
            "No, conservar");

        if (!confirmar)
            return;

        _cancelando = true;

        try
        {
            string token = await ObtenerTokenAsync();

            using var solicitud = new HttpRequestMessage(
                HttpMethod.Patch,
                $"api/appointments/{cita.Id}/cancel");

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var respuesta = await _http.SendAsync(solicitud);

            string contenido =
                await respuesta.Content.ReadAsStringAsync();

            using var documento = JsonDocument.Parse(contenido);

            var raiz = documento.RootElement;

            string mensaje =
                LeerTexto(raiz, "message") ??
                "No se recibió un mensaje del servidor.";

            bool exito =
                respuesta.IsSuccessStatusCode &&
                (!raiz.TryGetProperty("success", out var valor) ||
                 valor.ValueKind == JsonValueKind.True);

            if (!exito)
            {
                await MostrarAlertaAsync(
                    "No se pudo cancelar",
                    mensaje);
                return;
            }

            await MostrarAlertaAsync(
                "Resultado de la cancelación 💗",
                mensaje);
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Error",
                "No fue posible completar la solicitud: " +
                ex.Message +
                "\n\nActualiza tus citas antes de intentar otra vez.");
        }
        finally
        {
            _cancelando = false;
            await CargarCitasAsync();
        }
    }

    // =========================================
    // CALIFICAR SERVICIO
    // =========================================

    [RelayCommand]
    private async Task CalificarCitaAsync(CitaCliente? cita)
    {
        if (cita == null || !cita.PuedeCalificar)
            return;

        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(CreateReviewPage)}?citaId={cita.Id}");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "No se pudo abrir la reseña",
                ex.Message);
        }
    }

    // =========================================
    // NAVEGACIÓN
    // =========================================

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    // =========================================
    // DIÁLOGOS
    // =========================================

    private static Task MostrarAlertaAsync(
        string titulo, string mensaje)
    {
        var pagina = Shell.Current?.CurrentPage;

        if (pagina == null)
            return Task.CompletedTask;

        return pagina.DisplayAlertAsync(
            titulo, mensaje, "Aceptar");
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
            titulo, mensaje, aceptar, cancelar);
    }

    // =========================================
    // UTILIDADES JSON
    // =========================================

    private static string? LeerTexto(
        JsonElement elemento, string propiedad)
    {
        if (elemento.ValueKind != JsonValueKind.Object ||
            !elemento.TryGetProperty(propiedad, out var valor))
            return null;

        return valor.ValueKind switch
        {
            JsonValueKind.String => valor.GetString(),
            JsonValueKind.Number => valor.ToString(),
            _ => null
        };
    }

    private static int LeerEntero(
        JsonElement elemento, string propiedad)
    {
        if (elemento.ValueKind == JsonValueKind.Object &&
            elemento.TryGetProperty(propiedad, out var valor) &&
            valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetInt32(out int numero))
        {
            return numero;
        }

        return 0;
    }

    private static decimal? LeerDecimal(
        JsonElement elemento, string propiedad)
    {
        string? texto = LeerTexto(elemento, propiedad);

        if (decimal.TryParse(
            texto,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out decimal numero))
        {
            return numero;
        }

        return null;
    }
}
