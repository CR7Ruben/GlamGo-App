using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel;
using GlamGo.Mobile.Services;

namespace GlamGo.Mobile;

public partial class BookingPage : ContentPage, IQueryAttributable
{
    private static readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private int _negocioId;
    private int _servicioInicialId;
    private int _versionDisponibilidad;

    private bool _cargandoDatos;
    private bool _datosCargados;
    private bool _actualizandoPicker;
    private bool _actualizandoEstilistas;
    private bool _confirmando;

    private readonly List<ServicioReserva> _servicios = new();

    private HorarioReserva? _horarioSeleccionado;
    private EstilistaReserva? _estilistaSeleccionada;

    public BookingPage()
    {
        InitializeComponent();

        FechaPicker.MinimumDate = DateTime.Today;
        FechaPicker.Date = DateTime.Today;

        ConfirmButton.IsEnabled = false;
        EstilistaSection.IsVisible = false;
    }

    // RECIBIR PARÁMETROS DE NAVEGACIÓN

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        int negocioId = ObtenerIdQuery(query, "negocioId");
        int servicioId = ObtenerIdQuery(query, "servicioId");

        if (negocioId > 0)
        {
            if (_negocioId != negocioId)
                _datosCargados = false;

            _negocioId = negocioId;
        }

        _servicioInicialId = servicioId;
    }

    private static int ObtenerIdQuery(
        IDictionary<string, object> query,
        string clave)
    {
        if (!query.TryGetValue(clave, out var valor))
            return 0;

        string texto = Uri.UnescapeDataString(
            valor?.ToString() ?? "");

        return int.TryParse(texto, out int id) ? id : 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_negocioId <= 0)
        {
            HorariosInfoLabel.Text = "No se recibió un negocio válido.";
            return;
        }

        if (_cargandoDatos)
            return;

        if (_datosCargados)
        {
            await CargarDisponibilidadAsync();
            return;
        }

        await CargarDatosAsync();
    }

    // CARGAR NEGOCIO Y SERVICIOS

    private async Task CargarDatosAsync()
    {
        _cargandoDatos = true;
        MostrarCarga(true);

        try
        {
            await CargarNegocioAsync();
            await CargarServiciosAsync();

            _datosCargados = true;
        }
        catch (Exception ex)
        {
            HorariosInfoLabel.Text = "No se pudieron cargar los datos.";

            await DisplayAlertAsync(
                "Error", ex.Message, "Aceptar");
        }
        finally
        {
            _cargandoDatos = false;
            MostrarCarga(false);
        }
    }

    private async Task CargarNegocioAsync()
    {
        using var respuesta = await _http.GetAsync(
            $"api/businesses/{_negocioId}");

        using var documento = await LeerRespuestaAsync(respuesta);

        var negocio = ObtenerPropiedad(
            documento.RootElement, "data");

        if (negocio.ValueKind != JsonValueKind.Object)
            throw new Exception("No se encontró el negocio.");

        string nombre = LeerTexto(negocio, "nombre")
                        ?? "Salón de belleza";

        SalonNameLabel.Text = "🌸 " + nombre;
    }

    private async Task CargarServiciosAsync()
    {
        using var respuesta = await _http.GetAsync(
            $"api/services/business/{_negocioId}");

        using var documento = await LeerRespuestaAsync(respuesta);

        var data = ObtenerPropiedad(
            documento.RootElement, "data");

        var serviciosJson = ObtenerPropiedad(data, "servicios");

        if (serviciosJson.ValueKind != JsonValueKind.Array)
            throw new Exception("No se recibió una lista válida de servicios.");

        _servicios.Clear();

        foreach (var item in serviciosJson.EnumerateArray())
        {
            int id = LeerEntero(item, "id");

            if (id <= 0)
                continue;

            _servicios.Add(new ServicioReserva
            {
                Id = id,
                Nombre = LeerTexto(item, "nombre") ?? "Servicio",
                Precio = LeerDecimal(item, "precio"),
                DuracionMin = LeerEntero(item, "duracion_min")
            });
        }

        _actualizandoPicker = true;

        ServicioPicker.ItemsSource = null;
        ServicioPicker.ItemsSource = _servicios;

        var inicial = _servicios.FirstOrDefault(
            s => s.Id == _servicioInicialId);

        if (inicial != null)
            ServicioPicker.SelectedItem = inicial;
        else if (_servicios.Count > 0)
            ServicioPicker.SelectedIndex = 0;

        _actualizandoPicker = false;

        if (_servicios.Count == 0)
        {
            HorariosInfoLabel.Text =
                "Este negocio todavía no tiene servicios.";
            ConfirmButton.IsEnabled = false;
            return;
        }

        await CargarDisponibilidadAsync();
    }

    // CAMBIAR SERVICIO Y FECHA

    private async void OnServiceChanged(
        object? sender, EventArgs e)
    {
        if (_actualizandoPicker || _cargandoDatos)
            return;

        await CargarDisponibilidadAsync();
    }

    private async void OnDateSelected(
        object? sender, DateChangedEventArgs e)
    {
        if (_cargandoDatos)
            return;

        await CargarDisponibilidadAsync();
    }

    // CONSULTAR DISPONIBILIDAD REAL

    private async Task CargarDisponibilidadAsync()
    {
        int version = ++_versionDisponibilidad;

        _horarioSeleccionado = null;
        LimpiarEstilistas();

        HorariosLayout.Children.Clear();
        ConfirmButton.IsEnabled = false;

        ActualizarResumen();

        if (ServicioPicker.SelectedItem is not ServicioReserva servicio)
        {
            HorariosInfoLabel.Text = "Selecciona un servicio.";
            return;
        }

        DateTime fechaSeleccionada =
            FechaPicker.Date ?? DateTime.Today;

        if (fechaSeleccionada.Date < DateTime.Today)
        {
            HorariosInfoLabel.Text = "Selecciona una fecha futura.";
            return;
        }

        MostrarCarga(true);
        HorariosInfoLabel.Text = "Consultando horarios disponibles...";

        try
        {
            string fecha = fechaSeleccionada.ToString(
                "yyyy-MM-dd", CultureInfo.InvariantCulture);

            string ruta =
                $"api/availability/service/{servicio.Id}?fecha={fecha}";

            using var respuesta = await _http.GetAsync(ruta);
            using var documento = await LeerRespuestaAsync(respuesta);

            if (version != _versionDisponibilidad)
                return;

            var data = ObtenerPropiedad(
                documento.RootElement, "data");

            var horariosJson = ObtenerPropiedad(data, "horarios");

            if (horariosJson.ValueKind != JsonValueKind.Array)
                throw new Exception(
                    "No se recibió la disponibilidad del servicio.");

            var horarios = new List<HorarioReserva>();

            foreach (var item in horariosJson.EnumerateArray())
            {
                string? inicioTexto = LeerTexto(item, "inicio");

                if (!DateTimeOffset.TryParse(
                    inicioTexto,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var inicio))
                {
                    continue;
                }

                var estilistasDisponibles =
                    new List<EstilistaReserva>();

                var estilistasJson = ObtenerPropiedad(
                    item, "estilistas_disponibles");

                if (estilistasJson.ValueKind == JsonValueKind.Array)
                {
                    foreach (var estilista in estilistasJson.EnumerateArray())
                    {
                        int id = LeerEntero(estilista, "id");

                        if (id <= 0)
                            continue;

                        estilistasDisponibles.Add(new EstilistaReserva
                        {
                            Id = id,
                            Nombre = LeerTexto(estilista, "nombre")
                                     ?? "Estilista"
                        });
                    }
                }

                if (estilistasDisponibles.Count == 0)
                    continue;

                horarios.Add(new HorarioReserva
                {
                    Inicio = inicio,
                    EstilistasDisponibles = estilistasDisponibles
                });
            }

            if (horarios.Count == 0)
            {
                HorariosInfoLabel.Text =
                    "No hay horarios disponibles para esta fecha.";
                return;
            }

            HorariosInfoLabel.Text =
                "Selecciona uno de los horarios disponibles.";

            foreach (var horario in horarios)
            {
                var boton = new Button
                {
                    Text = horario.HoraTexto,
                    Margin = new Thickness(0, 0, 10, 10),
                    BackgroundColor = Color.FromArgb("#FCE4EC"),
                    TextColor = Color.FromArgb("#A63D69"),
                    CornerRadius = 12,
                    CommandParameter = horario
                };

                boton.Clicked += OnTimeClicked;

                HorariosLayout.Children.Add(boton);
            }
        }
        catch (Exception ex)
        {
            if (version != _versionDisponibilidad)
                return;

            HorariosInfoLabel.Text =
                "No se pudieron consultar los horarios.";

            await DisplayAlertAsync(
                "Disponibilidad", ex.Message, "Aceptar");
        }
        finally
        {
            if (version == _versionDisponibilidad)
                MostrarCarga(false);
        }
    }

    // SELECCIONAR HORARIO

    private void OnTimeClicked(object? sender, EventArgs e)
    {
        if (sender is not Button boton ||
            boton.CommandParameter is not HorarioReserva horario)
            return;

        _horarioSeleccionado = horario;

        foreach (var elemento in HorariosLayout.Children)
        {
            if (elemento is Button opcion)
            {
                bool seleccionado = ReferenceEquals(
                    opcion.CommandParameter, horario);

                opcion.BackgroundColor = Color.FromArgb(
                    seleccionado ? "#D85C89" : "#FCE4EC");

                opcion.TextColor = Color.FromArgb(
                    seleccionado ? "#FFFFFF" : "#A63D69");
            }
        }

        CargarEstilistasDelHorario(horario);
        ActualizarResumen();
    }

    // MOSTRAR ESTILISTAS DISPONIBLES

    private void CargarEstilistasDelHorario(HorarioReserva horario)
    {
        _actualizandoEstilistas = true;
        _estilistaSeleccionada = null;

        EstilistaPicker.SelectedItem = null;
        EstilistaPicker.ItemsSource = null;

        EstilistaPicker.ItemsSource =
            horario.EstilistasDisponibles;

        EstilistaSection.IsVisible =
            horario.EstilistasDisponibles.Count > 0;

        if (horario.EstilistasDisponibles.Count == 1)
        {
            EstilistaPicker.SelectedIndex = 0;
            _estilistaSeleccionada =
                horario.EstilistasDisponibles[0];
        }

        _actualizandoEstilistas = false;

        ActualizarEstadoConfirmacion();
        ActualizarResumen();
    }

    private void LimpiarEstilistas()
    {
        _actualizandoEstilistas = true;

        _estilistaSeleccionada = null;

        EstilistaPicker.SelectedItem = null;
        EstilistaPicker.ItemsSource = null;

        EstilistaSection.IsVisible = false;

        _actualizandoEstilistas = false;

        ConfirmButton.IsEnabled = false;
    }

    // SELECCIONAR ESTILISTA

    private void OnStylistChanged(object? sender, EventArgs e)
    {
        if (_actualizandoEstilistas)
            return;

        _estilistaSeleccionada =
            EstilistaPicker.SelectedItem as EstilistaReserva;

        ActualizarEstadoConfirmacion();
        ActualizarResumen();
    }

    private void ActualizarEstadoConfirmacion()
    {
        ConfirmButton.IsEnabled =
            !_confirmando &&
            _horarioSeleccionado != null &&
            _estilistaSeleccionada != null &&
            _horarioSeleccionado.EstilistasDisponibles.Any(
                e => e.Id == _estilistaSeleccionada.Id);
    }

    // RESUMEN DE LA CITA

    private void ActualizarResumen()
    {
        if (ServicioPicker.SelectedItem is not ServicioReserva servicio)
        {
            ResumenLabel.Text = "Selecciona un servicio.";
            return;
        }

        string horario = _horarioSeleccionado == null
            ? "Sin seleccionar"
            : _horarioSeleccionado.HoraTexto;

        string estilista = _estilistaSeleccionada?.Nombre
                           ?? "Sin seleccionar";

        ResumenLabel.Text =
            $"Salón: {SalonNameLabel.Text}\n" +
            $"Servicio: {servicio.Nombre}\n" +
            $"Precio: {servicio.PrecioTexto}\n" +
            $"Duración: {servicio.DuracionMin} minutos\n" +
            $"Fecha: {FechaPicker.Date:dd/MM/yyyy}\n" +
            $"Horario: {horario}\n" +
            $"Estilista: {estilista}";
    }

    // CONFIRMAR RESERVACIÓN

    private async void OnConfirmClicked(object? sender, EventArgs e)
    {
        if (_confirmando)
            return;

        if (ServicioPicker.SelectedItem is not ServicioReserva servicio)
        {
            await DisplayAlertAsync(
                "Servicio requerido",
                "Selecciona un servicio.",
                "Aceptar");
            return;
        }

        if (_horarioSeleccionado == null)
        {
            await DisplayAlertAsync(
                "Horario requerido",
                "Selecciona un horario disponible.",
                "Aceptar");
            return;
        }

        if (_estilistaSeleccionada == null ||
            !_horarioSeleccionado.EstilistasDisponibles.Any(
                e => e.Id == _estilistaSeleccionada.Id))
        {
            await DisplayAlertAsync(
                "Estilista requerida",
                "Selecciona una estilista disponible para el horario.",
                "Aceptar");
            return;
        }

        string? token = await SecureStorage.Default.GetAsync(
            "auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            await DisplayAlertAsync(
                "Inicia sesión",
                "Debes iniciar sesión como cliente para reservar una cita.",
                "Aceptar");
            return;
        }

        _confirmando = true;
        ConfirmButton.IsEnabled = false;
        ConfirmButton.Text = "Guardando cita...";

        try
        {
            var datos = new
            {
                servicio_id = servicio.Id,

                inicio = _horarioSeleccionado.Inicio
                    .ToUniversalTime()
                    .ToString(
                        "yyyy-MM-ddTHH:mm:ss.fffZ",
                        CultureInfo.InvariantCulture),

                estilista_id = _estilistaSeleccionada.Id
            };

            using var solicitud = new HttpRequestMessage(
                HttpMethod.Post,
                "api/appointments");

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            solicitud.Content = JsonContent.Create(datos);

            using var respuesta = await _http.SendAsync(solicitud);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new Exception(
                    "Tu sesión expiró. Inicia sesión nuevamente.");
            }

            if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new Exception(
                    "Tu cuenta no tiene permisos de cliente para crear reservaciones.");
            }

            using var documento = await LeerRespuestaAsync(respuesta);

            int citaId = LeerEntero(
                ObtenerPropiedad(documento.RootElement, "data"), "id");

            if (citaId <= 0)
                throw new Exception(
                    "La cita se creó, pero no recibimos su identificador. Revísala en Mis citas.");

            // Si el checkout falla, la cita queda apartada y se puede pagar después desde Mis citas
            string? urlPago = null;
            string? errorPago = null;

            try
            {
                urlPago = await PagoService.ObtenerUrlCheckoutAsync(citaId, token);
            }
            catch (Exception ex)
            {
                errorPago = ex.Message;
            }

            if (urlPago != null)
            {
                await DisplayAlertAsync(
                    "Cita apartada 💗",
                    "Para confirmarla, completa el pago en el navegador. " +
                    "Cuando termines, regresa a la app.",
                    "Ir a pagar");

                await Browser.Default.OpenAsync(
                    urlPago, BrowserLaunchMode.SystemPreferred);
            }
            else
            {
                await DisplayAlertAsync(
                    "Cita apartada",
                    "No se pudo abrir el pago ahora (" + errorPago +
                    "). Puedes pagarla desde Mis citas.",
                    "Aceptar");
            }

            await Shell.Current.GoToAsync(
                nameof(MyAppointmentsPage));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "No se pudo reservar",
                ex.Message,
                "Aceptar");
        }
        finally
        {
            _confirmando = false;
            ConfirmButton.Text = "Confirmar reservación 💗";
            ActualizarEstadoConfirmacion();
        }
    }

    // VOLVER

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    // INDICADOR DE CARGA

    private void MostrarCarga(bool mostrar)
    {
        LoadingIndicator.IsVisible = mostrar;
        LoadingIndicator.IsRunning = mostrar;
    }

    // LEER RESPUESTAS DE LA API

    private static async Task<JsonDocument> LeerRespuestaAsync(
        HttpResponseMessage respuesta)
    {
        string contenido =
            await respuesta.Content.ReadAsStringAsync();

        JsonDocument documento;

        try
        {
            documento = JsonDocument.Parse(contenido);
        }
        catch (JsonException)
        {
            throw new Exception(
                "El servidor devolvió una respuesta inválida.");
        }

        var raiz = documento.RootElement;

        bool exito = respuesta.IsSuccessStatusCode;

        var propiedadExito = ObtenerPropiedad(raiz, "success");

        if (propiedadExito.ValueKind == JsonValueKind.False)
            exito = false;

        if (!exito)
        {
            string mensaje = LeerTexto(raiz, "message")
                             ?? $"Error HTTP {(int)respuesta.StatusCode}";

            documento.Dispose();
            throw new Exception(mensaje);
        }

        return documento;
    }

    private static JsonElement ObtenerPropiedad(
        JsonElement elemento, string nombre)
    {
        if (elemento.ValueKind == JsonValueKind.Object &&
            elemento.TryGetProperty(nombre, out var valor))
        {
            return valor;
        }

        return default;
    }

    private static string? LeerTexto(
        JsonElement elemento, string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.String)
            return valor.GetString();

        if (valor.ValueKind == JsonValueKind.Number)
            return valor.ToString();

        return null;
    }

    private static int LeerEntero(
        JsonElement elemento, string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetInt32(out int numero))
        {
            return numero;
        }

        if (valor.ValueKind == JsonValueKind.String &&
            int.TryParse(valor.GetString(), out int numeroTexto))
        {
            return numeroTexto;
        }

        return 0;
    }

    private static decimal LeerDecimal(
        JsonElement elemento, string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetDecimal(out decimal numero))
        {
            return numero;
        }

        if (valor.ValueKind == JsonValueKind.String &&
            decimal.TryParse(
                valor.GetString(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal numeroTexto))
        {
            return numeroTexto;
        }

        return 0;
    }
}

// MODELO DE SERVICIO

public class ServicioReserva
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public decimal Precio { get; set; }
    public int DuracionMin { get; set; }

    public string PrecioTexto =>
        Precio.ToString(
            "C2", CultureInfo.GetCultureInfo("es-MX"));

    public string NombrePrecio =>
        $"{Nombre} - {PrecioTexto}";
}

// MODELO DE ESTILISTA

public class EstilistaReserva
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

// MODELO DE HORARIO

public class HorarioReserva
{
    public DateTimeOffset Inicio { get; set; }

    public List<EstilistaReserva> EstilistasDisponibles
        { get; set; } = new();

    private static readonly TimeZoneInfo ZonaSonora =
        TimeZoneInfo.FindSystemTimeZoneById(
            "America/Hermosillo");

    public string HoraTexto
    {
        get
        {
            var horaLocal = TimeZoneInfo.ConvertTime(
                Inicio, ZonaSonora);

            return horaLocal.ToString(
                "h:mm tt",
                CultureInfo.GetCultureInfo("es-MX"));
        }
    }
}