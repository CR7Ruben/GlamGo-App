using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;
using GlamGo.Mobile.Services;

namespace GlamGo.Mobile;

public partial class MyAppointmentsPage : ContentPage
{
    private const int CitasPorPagina = 5;

    private static readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private static readonly CultureInfo CulturaMx =
        CultureInfo.GetCultureInfo("es-MX");

    private static readonly TimeZoneInfo ZonaSonora = ObtenerZonaSonora();

    private static TimeZoneInfo ObtenerZonaSonora()
    {
        foreach (var id in new[] { "America/Hermosillo", "US Mountain Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.Local;
    }

    private List<CitaCliente> _todasLasCitas = new();

    private int _paginaProximas = 1;
    private int _paginaHistorial = 1;

    private bool _mostrarHistorial;
    private bool _cargando;
    private bool _cancelando;
    private bool _procesandoPago;

    public MyAppointmentsPage()
    {
        InitializeComponent();
        ActualizarPestanas();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarCitasAsync();
    }

    // ==========================
    // CONSULTAR CITAS REALES
    // ==========================

    private async Task CargarCitasAsync()
    {
        if (_cargando || _cancelando)
        {
            CitasRefreshView.IsRefreshing = false;
            return;
        }

        _cargando = true;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        ErrorLabel.IsVisible = false;
        RetryButton.IsVisible = false;

        try
        {
            string token = await ObtenerTokenAsync();

            using var solicitud = new HttpRequestMessage(
                HttpMethod.Get,
                "api/appointments/my");

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var respuesta =
                await _http.SendAsync(solicitud);

            string contenido =
                await respuesta.Content.ReadAsStringAsync();

            using var documento =
                JsonDocument.Parse(contenido);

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
            {
                citas.Add(ConvertirCita(item));
            }

            _todasLasCitas = citas;

            MostrarPaginaActual();
        }
        catch (Exception ex)
        {
            _todasLasCitas.Clear();

            UpcomingAppointmentsLayout.Children.Clear();
            HistoryAppointmentsLayout.Children.Clear();

            EmptyUpcomingLabel.IsVisible = false;
            EmptyHistoryLabel.IsVisible = false;
            PaginationSection.IsVisible = false;

            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
            RetryButton.IsVisible = true;
        }
        finally
        {
            _cargando = false;

            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;

            CitasRefreshView.IsRefreshing = false;
        }
    }

    private static async Task<string> ObtenerTokenAsync()
    {
        string? token =
            await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new Exception(
                "Debes iniciar sesión para consultar tus citas.");
        }

        return token;
    }

    // ==========================
    // CONVERTIR RESPUESTA API
    // ==========================

    private static CitaCliente ConvertirCita(JsonElement item)
    {
        DateTimeOffset? inicio = null;

        string? fechaTexto =
            LeerTexto(item, "inicio");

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

            Negocio =
                LeerTexto(item, "negocio_nombre")
                ?? "Salón de belleza",

            Servicio =
                LeerTexto(item, "servicio_nombre")
                ?? "Servicio de belleza",

            Estilista =
                LeerTexto(item, "estilista_nombre")
                ?? "Sin estilista asignada",

            Estado =
                LeerTexto(item, "estado")
                ?? "desconocido",

            EstadoPago =
                LeerTexto(item, "estado_pago")
                ?? "desconocido",

            Inicio = inicio,

            Precio =
                LeerDecimal(item, "precio_snapshot")
        };
    }

    // ==========================
    // FILTRAR CITAS
    // ==========================

    private List<CitaCliente> ObtenerProximas()
    {
        var ahora = DateTimeOffset.UtcNow;

        return _todasLasCitas
            .Where(c =>
                c.Inicio.HasValue &&
                c.Inicio.Value > ahora &&
                EsEstadoActivo(c.Estado))
            .OrderBy(c => c.Inicio)
            .ToList();
    }

    private List<CitaCliente> ObtenerHistorial()
    {
        var ahora = DateTimeOffset.UtcNow;

        return _todasLasCitas
            .Where(c =>
                !c.Inicio.HasValue ||
                c.Inicio.Value <= ahora ||
                !EsEstadoActivo(c.Estado))
            .OrderByDescending(c => c.Inicio)
            .ToList();
    }

    private static bool EsEstadoActivo(string estado)
    {
        return estado.Equals(
                   "pendiente",
                   StringComparison.OrdinalIgnoreCase)
            || estado.Equals(
                   "confirmada",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsPendientePago(CitaCliente cita) =>
        cita.EstadoPago.Equals("pendiente", StringComparison.OrdinalIgnoreCase) &&
        EsEstadoActivo(cita.Estado);

    // ==========================
    // MOSTRAR PÁGINA ACTUAL
    // ==========================

    private void MostrarPaginaActual()
    {
        ActualizarPestanas();

        var citas = _mostrarHistorial
            ? ObtenerHistorial()
            : ObtenerProximas();

        int totalPaginas = Math.Max(
            1,
            (int)Math.Ceiling(
                citas.Count / (double)CitasPorPagina));

        int paginaActual = _mostrarHistorial
            ? _paginaHistorial
            : _paginaProximas;

        paginaActual = Math.Clamp(
            paginaActual, 1, totalPaginas);

        if (_mostrarHistorial)
            _paginaHistorial = paginaActual;
        else
            _paginaProximas = paginaActual;

        var citasPagina = citas
            .Skip((paginaActual - 1) * CitasPorPagina)
            .Take(CitasPorPagina)
            .ToList();

        var contenedor = _mostrarHistorial
            ? HistoryAppointmentsLayout
            : UpcomingAppointmentsLayout;

        contenedor.Children.Clear();

        foreach (var cita in citasPagina)
        {
            contenedor.Children.Add(
                CrearTarjeta(cita, !_mostrarHistorial));
        }

        EmptyUpcomingLabel.IsVisible =
            !_mostrarHistorial && citas.Count == 0;

        EmptyHistoryLabel.IsVisible =
            _mostrarHistorial && citas.Count == 0;

        PaginationSection.IsVisible = totalPaginas > 1;

        PageInfoLabel.Text =
            $"Página {paginaActual} de {totalPaginas} " +
            $"· {citas.Count} citas";

        PreviousPageButton.IsEnabled = paginaActual > 1;
        NextPageButton.IsEnabled = paginaActual < totalPaginas;

        PreviousPageButton.Opacity =
            paginaActual > 1 ? 1 : 0.4;

        NextPageButton.Opacity =
            paginaActual < totalPaginas ? 1 : 0.4;
    }

    // ==========================
    // CAMBIAR PESTAÑAS
    // ==========================

    private void ActualizarPestanas()
    {
        UpcomingSection.IsVisible = !_mostrarHistorial;
        HistorySection.IsVisible = _mostrarHistorial;

        UpcomingTabButton.BackgroundColor =
            Color.FromArgb(
                _mostrarHistorial ? "#FFF0F5" : "#D85C89");

        UpcomingTabButton.TextColor =
            Color.FromArgb(
                _mostrarHistorial ? "#D85C89" : "#FFFFFF");

        HistoryTabButton.BackgroundColor =
            Color.FromArgb(
                _mostrarHistorial ? "#D85C89" : "#FFF0F5");

        HistoryTabButton.TextColor =
            Color.FromArgb(
                _mostrarHistorial ? "#FFFFFF" : "#D85C89");
    }

    private async void OnUpcomingTabClicked(
        object sender, EventArgs e)
    {
        _mostrarHistorial = false;
        MostrarPaginaActual();
        await AppointmentsScrollView.ScrollToAsync(
            0, 0, false);
    }

    private async void OnHistoryTabClicked(
        object sender, EventArgs e)
    {
        _mostrarHistorial = true;
        MostrarPaginaActual();
        await AppointmentsScrollView.ScrollToAsync(
            0, 0, false);
    }

    // ==========================
    // PAGINACIÓN
    // ==========================

    private async void OnPreviousPageClicked(
        object sender, EventArgs e)
    {
        if (_mostrarHistorial)
        {
            if (_paginaHistorial <= 1)
                return;

            _paginaHistorial--;
        }
        else
        {
            if (_paginaProximas <= 1)
                return;

            _paginaProximas--;
        }

        MostrarPaginaActual();

        await AppointmentsScrollView.ScrollToAsync(
            0, 0, true);
    }

    private async void OnNextPageClicked(
        object sender, EventArgs e)
    {
        if (_mostrarHistorial)
            _paginaHistorial++;
        else
            _paginaProximas++;

        MostrarPaginaActual();

        await AppointmentsScrollView.ScrollToAsync(
            0, 0, true);
    }


    // ==========================
    // CREAR TARJETAS
    // ==========================

    private View CrearTarjeta(
        CitaCliente cita,
        bool proxima)
    {
        var contenido = new VerticalStackLayout
        {
            Spacing = 11
        };

        contenido.Children.Add(CrearLabel(
            "🌸 " + cita.Negocio,
            18, "#4A3440", true));

        contenido.Children.Add(CrearLabel(
            "✨ " + cita.Servicio,
            15, "#4A3440"));

        contenido.Children.Add(CrearLabel(
            "👩‍🎨 Estilista: " + cita.Estilista,
            14, "#666666"));

        string fechaTexto = "Fecha no disponible";

        if (cita.Inicio.HasValue)
        {
            var fechaLocal = TimeZoneInfo.ConvertTime(
                cita.Inicio.Value,
                ZonaSonora);

            fechaTexto = fechaLocal.ToString(
                "dd 'de' MMMM 'de' yyyy · hh:mm tt",
                CulturaMx);
        }

        contenido.Children.Add(CrearLabel(
            "📅 " + fechaTexto,
            14, "#666666"));

        string estado = cita.Estado?.ToLowerInvariant() ?? "";

        string colorEstado = estado switch
        {
            "confirmada" => "#2E8B57",
            "pendiente" => "#C58A20",
            "cancelada" => "#B94A48",
            "completada" => "#2E8B57",
            "expirada" => "#B94A48",
            "no_asistio" => "#B94A48",
            _ => "#666666"
        };

        contenido.Children.Add(CrearLabel(
            "Estado: " + PrimeraMayuscula(cita.Estado),
            14, colorEstado, true));

        contenido.Children.Add(CrearLabel(
            "Pago: " + PrimeraMayuscula(cita.EstadoPago),
            14, "#666666"));

        if (cita.Precio.HasValue)
        {
            contenido.Children.Add(CrearLabel(
                "Total: " + cita.Precio.Value.ToString(
                    "C2", CulturaMx),
                16, "#D85C89", true));
        }

        // ==========================
        // BOTONES DE PAGO
        // ==========================

        if (proxima && cita.Id > 0 && EsPendientePago(cita))
        {
            var botonPagar = new Button
            {
                Text = "Pagar cita",
                BackgroundColor = Color.FromArgb("#D85C89"),
                TextColor = Colors.White,
                CornerRadius = 12,
                Margin = new Thickness(0, 5, 0, 0)
            };

            var botonYaPague = new Button
            {
                Text = "Ya pagué",
                BackgroundColor = Color.FromArgb("#FFF0F5"),
                TextColor = Color.FromArgb("#D85C89"),
                CornerRadius = 12
            };

            botonPagar.Clicked += async (sender, args) =>
                await PagarCitaAsync(cita);

            botonYaPague.Clicked += async (sender, args) =>
                await VerificarPagoAsync(cita);

            contenido.Children.Add(botonPagar);
            contenido.Children.Add(botonYaPague);
        }

        // ==========================
        // BOTÓN CANCELAR CITA
        // ==========================

        if (proxima && cita.Id > 0)
        {
            var botonCancelar = new Button
            {
                Text = "Cancelar cita",
                BackgroundColor = Color.FromArgb("#FFF0F5"),
                TextColor = Color.FromArgb("#D85C89"),
                CornerRadius = 12,
                Margin = new Thickness(0, 5, 0, 0)
            };

            botonCancelar.Clicked += async (sender, args) =>
            {
                await CancelarCitaAsync(
                    cita, botonCancelar);
            };

            contenido.Children.Add(botonCancelar);
        }

        // ==========================
        // BOTÓN CALIFICAR SERVICIO
        // SOLO CITAS COMPLETADAS
        // ==========================

        if (!proxima &&
            cita.Id > 0 &&
            estado == "completada")
        {
            var botonResena = new Button
            {
                Text = "Calificar servicio",
                BackgroundColor = Color.FromArgb("#D85C89"),
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 12,
                HeightRequest = 48,
                Margin = new Thickness(0, 8, 0, 0)
            };

            botonResena.Clicked += async (sender, args) =>
            {
                botonResena.IsEnabled = false;

                try
                {
                    await Shell.Current.GoToAsync(
                        $"{nameof(CreateReviewPage)}?citaId={cita.Id}");
                }
                finally
                {
                    botonResena.IsEnabled = true;
                }
            };

            contenido.Children.Add(botonResena);
        }

        // ==========================
        // DISEÑO DE LA TARJETA
        // ==========================

        return new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#F2DCE5"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(18)
            },
            Padding = new Thickness(18),
            Content = contenido
        };
    }


    // ==========================
    // PAGO
    // ==========================

    // Crea la sesión de Stripe y abre la página de pago en el navegador
    private async Task PagarCitaAsync(CitaCliente cita)
    {
        if (_procesandoPago || _cancelando)
            return;

        _procesandoPago = true;

        try
        {
            string token = await ObtenerTokenAsync();

            string url = await PagoService.ObtenerUrlCheckoutAsync(cita.Id, token);

            await Browser.Default.OpenAsync(url, BrowserLaunchMode.SystemPreferred);

            await DisplayAlert(
                "Completa tu pago 💗",
                "Cuando termines en el navegador, regresa a GlamGo y toca \"Ya pagué\".",
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlert("No se pudo abrir el pago", ex.Message, "Aceptar");
        }
        finally
        {
            _procesandoPago = false;
        }
    }

    // Pregunta a la API si Stripe ya confirmó el pago y actualiza la lista
    private async Task VerificarPagoAsync(CitaCliente cita)
    {
        if (_procesandoPago)
            return;

        _procesandoPago = true;

        try
        {
            string token = await ObtenerTokenAsync();

            string? estado = await PagoService.VerificarPagoAsync(cita.Id, token);

            if (string.Equals(estado, "pagado", StringComparison.OrdinalIgnoreCase))
            {
                await DisplayAlert(
                    "Pago confirmado 💗",
                    "Tu cita ya está pagada.",
                    "Aceptar");
            }
            else
            {
                await DisplayAlert(
                    "Pago pendiente",
                    "Todavía no recibimos la confirmación del pago. " +
                    "Si ya pagaste, espera un momento y vuelve a tocar \"Ya pagué\".",
                    "Aceptar");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Pago", ex.Message, "Aceptar");
        }
        finally
        {
            _procesandoPago = false;
            await CargarCitasAsync();
        }
    }

    // ==========================
    // CANCELAR CITA
    // ==========================

    private async Task CancelarCitaAsync(
        CitaCliente cita,
        Button boton)
    {
        if (_cancelando || _cargando)
            return;

        bool confirmar = await DisplayAlert(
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

        boton.IsEnabled = false;
        boton.Text = "Cancelando...";

        try
        {
            string token = await ObtenerTokenAsync();

            using var solicitud = new HttpRequestMessage(
                HttpMethod.Patch,
                $"api/appointments/{cita.Id}/cancel");

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", token);

            using var respuesta =
                await _http.SendAsync(solicitud);

            string contenido =
                await respuesta.Content.ReadAsStringAsync();

            using var documento =
                JsonDocument.Parse(contenido);

            var raiz = documento.RootElement;

            string mensaje =
                LeerTexto(raiz, "message")
                ?? "No se recibió un mensaje del servidor.";

            bool exito =
                respuesta.IsSuccessStatusCode &&
                (!raiz.TryGetProperty(
                    "success", out var valor) ||
                 valor.ValueKind == JsonValueKind.True);

            if (!exito)
            {
                await DisplayAlert(
                    "No se pudo cancelar",
                    mensaje,
                    "Aceptar");

                return;
            }

            await DisplayAlert(
                "Resultado de la cancelación 💗",
                mensaje,
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Error",
                "No fue posible completar la solicitud: " +
                ex.Message +
                "\n\nActualiza tus citas antes de intentar otra vez.",
                "Aceptar");
        }
        finally
        {
            _cancelando = false;

            boton.IsEnabled = true;
            boton.Text = "Cancelar cita";

            await CargarCitasAsync();
        }
    }

    // ==========================
    // UTILIDADES
    // ==========================

    private static Label CrearLabel(
        string texto,
        double tamaño,
        string color,
        bool negrita = false)
    {
        return new Label
        {
            Text = texto,
            FontSize = tamaño,
            TextColor = Color.FromArgb(color),
            FontAttributes = negrita
                ? FontAttributes.Bold
                : FontAttributes.None
        };
    }

    private static string PrimeraMayuscula(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return "Desconocido";

        return char.ToUpperInvariant(texto[0]) +
               texto.Substring(1);
    }

    private static string? LeerTexto(
        JsonElement elemento,
        string propiedad)
    {
        if (elemento.ValueKind != JsonValueKind.Object ||
            !elemento.TryGetProperty(
                propiedad, out var valor))
        {
            return null;
        }

        return valor.ValueKind switch
        {
            JsonValueKind.String => valor.GetString(),
            JsonValueKind.Number => valor.ToString(),
            _ => null
        };
    }

    private static int LeerEntero(
        JsonElement elemento,
        string propiedad)
    {
        if (elemento.ValueKind == JsonValueKind.Object &&
            elemento.TryGetProperty(
                propiedad, out var valor) &&
            valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetInt32(out int numero))
        {
            return numero;
        }

        return 0;
    }

    private static decimal? LeerDecimal(
        JsonElement elemento,
        string propiedad)
    {
        string? texto = LeerTexto(
            elemento, propiedad);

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

    private async void OnBackClicked(
        object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnRefreshing(
        object sender, EventArgs e)
    {
        await CargarCitasAsync();
    }

    private async void OnRetryClicked(
        object sender, EventArgs e)
    {
        await CargarCitasAsync();
    }
}

public class CitaCliente
{
    public int Id { get; set; }
    public string Negocio { get; set; } = "";
    public string Servicio { get; set; } = "";
    public string Estilista { get; set; } = "";
    public string Estado { get; set; } = "";
    public string EstadoPago { get; set; } = "";
    public DateTimeOffset? Inicio { get; set; }
    public decimal? Precio { get; set; }
}