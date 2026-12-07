using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.ViewModels;

public partial class BookingViewModel : ObservableObject
{
    private readonly HttpClient _http;
    private readonly INotificacionService _notificaciones;

    private int _negocioId;
    private int _servicioInicialId;
    private int _versionDisponibilidad;
    private bool _cargandoDatos;
    private bool _datosCargados;
    private bool _confirmando;
    private HorarioReserva? _horarioSeleccionado;

    public ObservableCollection<ServicioReserva> Servicios { get; } = new();
    public ObservableCollection<HorarioReserva> Horarios { get; } = new();
    public ObservableCollection<EstilistaReserva> Estilistas { get; } = new();

    [ObservableProperty]
    private string salonName = "🌸 Cargando salón...";

    [ObservableProperty]
    private ServicioReserva? servicioSeleccionado;

    [ObservableProperty]
    private DateTime fechaSeleccionada = DateTime.Today;

    [ObservableProperty]
    private string horariosInfo =
        "Selecciona un servicio y una fecha para consultar los horarios.";

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool mostrarEstilistas;

    [ObservableProperty]
    private EstilistaReserva? estilistaSeleccionada;

    [ObservableProperty]
    private string resumen = "Selecciona un servicio y horario.";

    [ObservableProperty]
    private bool puedeConfirmar;

    [ObservableProperty]
    private string textoConfirmar = "Confirmar reservación 💗";

    public DateTime FechaMinima => DateTime.Today;

    public BookingViewModel(
        HttpClient http,
        INotificacionService notificaciones)
    {
        _http = http;
        _notificaciones = notificaciones;
    }

    public void EstablecerParametros(int negocioId, int servicioId)
    {
        if (_negocioId != negocioId)
        {
            _datosCargados = false;
            _versionDisponibilidad++;
            Servicios.Clear();
            Horarios.Clear();
            Estilistas.Clear();
            ServicioSeleccionado = null;
            EstilistaSeleccionada = null;
            _horarioSeleccionado = null;
            SalonName = "🌸 Cargando salón...";
        }

        _negocioId = negocioId;
        _servicioInicialId = servicioId;
    }

    public async Task InicializarAsync()
    {
        if (_negocioId <= 0)
        {
            HorariosInfo = "No se recibió un negocio válido.";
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

    private async Task CargarDatosAsync()
    {
        _cargandoDatos = true;
        IsLoading = true;

        try
        {
            await CargarNegocioAsync();
            await CargarServiciosAsync();
            _datosCargados = true;
        }
        catch (Exception ex)
        {
            HorariosInfo = "No se pudieron cargar los datos.";
            await MostrarAlertaAsync("Error", ex.Message);
        }
        finally
        {
            _cargandoDatos = false;
            IsLoading = false;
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

        SalonName = "🌸 " +
            (LeerTexto(negocio, "nombre") ?? "Salón de belleza");
    }

    private async Task CargarServiciosAsync()
    {
        using var respuesta = await _http.GetAsync(
            $"api/services/business/{_negocioId}");

        using var documento = await LeerRespuestaAsync(respuesta);

        var data = ObtenerPropiedad(documento.RootElement, "data");
        var serviciosJson = ObtenerPropiedad(data, "servicios");

        if (serviciosJson.ValueKind != JsonValueKind.Array)
            throw new Exception(
                "No se recibió una lista válida de servicios.");

        var servicios = new List<ServicioReserva>();

        foreach (var item in serviciosJson.EnumerateArray())
        {
            int id = LeerEntero(item, "id");
            if (id <= 0) continue;

            servicios.Add(new ServicioReserva
            {
                Id = id,
                Nombre = LeerTexto(item, "nombre") ?? "Servicio",
                Precio = LeerDecimal(item, "precio"),
                DuracionMin = LeerEntero(item, "duracion_min")
            });
        }

        Servicios.Clear();

        foreach (var servicio in servicios)
            Servicios.Add(servicio);

        ServicioSeleccionado =
            Servicios.FirstOrDefault(s => s.Id == _servicioInicialId)
            ?? Servicios.FirstOrDefault();

        if (Servicios.Count == 0)
        {
            HorariosInfo = "Este negocio todavía no tiene servicios.";
            PuedeConfirmar = false;
            return;
        }

        await CargarDisponibilidadAsync();
    }

    partial void OnServicioSeleccionadoChanged(ServicioReserva? value)
    {
        ActualizarResumen();

        if (!_cargandoDatos)
            _ = CargarDisponibilidadAsync();
    }

    partial void OnFechaSeleccionadaChanged(DateTime value)
    {
        ActualizarResumen();

        if (!_cargandoDatos)
            _ = CargarDisponibilidadAsync();
    }

    private async Task CargarDisponibilidadAsync()
    {
        int version = ++_versionDisponibilidad;

        _horarioSeleccionado = null;
        EstilistaSeleccionada = null;
        Horarios.Clear();
        Estilistas.Clear();
        MostrarEstilistas = false;
        PuedeConfirmar = false;
        ActualizarResumen();

        var servicio = ServicioSeleccionado;

        if (servicio == null)
        {
            HorariosInfo = "Selecciona un servicio.";
            return;
        }

        DateTime fechaSeleccionada = FechaSeleccionada;

        if (fechaSeleccionada.Date < DateTime.Today)
        {
            HorariosInfo = "Selecciona una fecha futura.";
            return;
        }

        IsLoading = true;
        HorariosInfo = "Consultando horarios disponibles...";

        try
        {
            string fecha = fechaSeleccionada.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);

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
                        if (id <= 0) continue;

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
                HorariosInfo =
                    "No hay horarios disponibles para esta fecha.";
                return;
            }

            foreach (var horario in horarios)
                Horarios.Add(horario);

            HorariosInfo =
                "Selecciona uno de los horarios disponibles.";
        }
        catch (Exception ex)
        {
            if (version != _versionDisponibilidad)
                return;

            HorariosInfo =
                "No se pudieron consultar los horarios.";

            await MostrarAlertaAsync(
                "Disponibilidad", ex.Message);
        }
        finally
        {
            if (version == _versionDisponibilidad)
                IsLoading = false;
        }
    }

    [RelayCommand]
    private void SeleccionarHorario(HorarioReserva? horario)
    {
        if (horario == null || IsLoading)
            return;

        _horarioSeleccionado = horario;

        foreach (var item in Horarios)
            item.IsSelected = ReferenceEquals(item, horario);

        Estilistas.Clear();
        EstilistaSeleccionada = null;

        foreach (var estilista in horario.EstilistasDisponibles)
            Estilistas.Add(estilista);

        MostrarEstilistas = Estilistas.Count > 0;

        if (Estilistas.Count == 1)
            EstilistaSeleccionada = Estilistas[0];

        ActualizarEstadoConfirmacion();
        ActualizarResumen();
    }

    partial void OnEstilistaSeleccionadaChanged(
        EstilistaReserva? value)
    {
        ActualizarEstadoConfirmacion();
        ActualizarResumen();
    }

    private void ActualizarEstadoConfirmacion()
    {
        PuedeConfirmar =
            !_confirmando &&
            !IsLoading &&
            _horarioSeleccionado != null &&
            EstilistaSeleccionada != null &&
            _horarioSeleccionado.EstilistasDisponibles.Any(
                e => e.Id == EstilistaSeleccionada.Id);
    }

    partial void OnIsLoadingChanged(bool value)
    {
        ActualizarEstadoConfirmacion();
    }

    private void ActualizarResumen()
    {
        var servicio = ServicioSeleccionado;

        if (servicio == null)
        {
            Resumen = "Selecciona un servicio.";
            return;
        }

        string horario = _horarioSeleccionado?.HoraTexto
                         ?? "Sin seleccionar";

        string estilista = EstilistaSeleccionada?.Nombre
                           ?? "Sin seleccionar";

        Resumen =
            $"Salón: {SalonName}\n" +
            $"Servicio: {servicio.Nombre}\n" +
            $"Precio: {servicio.PrecioTexto}\n" +
            $"Duración: {servicio.DuracionMin} minutos\n" +
            $"Fecha: {FechaSeleccionada:dd/MM/yyyy}\n" +
            $"Horario: {horario}\n" +
            $"Estilista: {estilista}";
    }

    [RelayCommand]
    private async Task ConfirmarAsync()
    {
        if (_confirmando)
            return;

        var servicio = ServicioSeleccionado;
        var horario = _horarioSeleccionado;
        var estilista = EstilistaSeleccionada;

        if (servicio == null)
        {
            await MostrarAlertaAsync(
                "Servicio requerido",
                "Selecciona un servicio.");
            return;
        }

        if (horario == null)
        {
            await MostrarAlertaAsync(
                "Horario requerido",
                "Selecciona un horario disponible.");
            return;
        }

        if (estilista == null ||
            !horario.EstilistasDisponibles.Any(
                e => e.Id == estilista.Id))
        {
            await MostrarAlertaAsync(
                "Estilista requerida",
                "Selecciona una estilista disponible para el horario.");
            return;
        }

        string? token;

        try
        {
            token = await SecureStorage.Default.GetAsync("auth_token");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Sesión",
                "No se pudo consultar tu sesión: " + ex.Message);
            return;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            await MostrarAlertaAsync(
                "Inicia sesión",
                "Debes iniciar sesión como cliente para reservar una cita.");
            return;
        }

        _confirmando = true;
        PuedeConfirmar = false;
        TextoConfirmar = "Guardando cita...";

        try
        {
            var datos = new
            {
                servicio_id = servicio.Id,

                inicio = horario.Inicio
                    .ToUniversalTime()
                    .ToString(
                        "yyyy-MM-ddTHH:mm:ss.fffZ",
                        CultureInfo.InvariantCulture),

                estilista_id = estilista.Id
            };

            using var solicitud = new HttpRequestMessage(
                HttpMethod.Post,
                "api/appointments");

            solicitud.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            solicitud.Content = JsonContent.Create(datos);

            using var respuesta = await _http.SendAsync(solicitud);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                throw new Exception(
                    "Tu sesión expiró. Inicia sesión nuevamente.");

            if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                throw new Exception(
                    "Tu cuenta no tiene permisos de cliente para crear reservaciones.");

            using var documento = await LeerRespuestaAsync(respuesta);

            int citaId = LeerEntero(
                ObtenerPropiedad(documento.RootElement, "data"),
                "id");

            if (citaId <= 0)
                throw new Exception(
                    "La cita se creó, pero no recibimos su identificador. Revísala en Mis citas.");

            // NOTIFICACIÓN LOCAL DE CITA APARTADA
            try
            {
                await _notificaciones.MostrarAsync(
                    "¡Reservación creada! 💗",
                    $"Tu cita #{citaId} en {SalonName} fue apartada. " +
                    "Completa el pago para continuar con la confirmación.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "No se pudo mostrar la notificación: " + ex.Message);
            }

            // STRIPE: la cita permanece apartada si falla el pago.
            string? urlPago = null;
            string? errorPago = null;

            try
            {
                urlPago = await PagoService.ObtenerUrlCheckoutAsync(
                    citaId, token);
            }
            catch (Exception ex)
            {
                errorPago = ex.Message;
            }

            if (!string.IsNullOrWhiteSpace(urlPago))
            {
                await MostrarAlertaAsync(
                    "Cita apartada 💗",
                    "Para confirmarla, completa el pago en el navegador. " +
                    "Cuando termines, regresa a la app.",
                    "Ir a pagar");

                try
                {
                    await Browser.Default.OpenAsync(
                        urlPago,
                        BrowserLaunchMode.SystemPreferred);
                }
                catch (Exception ex)
                {
                    await MostrarAlertaAsync(
                        "Pago pendiente",
                        "No se pudo abrir el navegador (" + ex.Message +
                        "). Puedes pagar desde Mis citas.");
                }
            }
            else
            {
                await MostrarAlertaAsync(
                    "Cita apartada",
                    "No se pudo abrir el pago ahora (" +
                    (errorPago ?? "Enlace no disponible") +
                    "). Puedes pagarla desde Mis citas.");
            }

            await Shell.Current.GoToAsync(
                nameof(MyAppointmentsPage));
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "No se pudo reservar",
                ex.Message);
        }
        finally
        {
            _confirmando = false;
            TextoConfirmar = "Confirmar reservación 💗";
            ActualizarEstadoConfirmacion();
        }
    }

    // BOTÓN DE PRUEBA PARA LA DEMOSTRACIÓN
    [RelayCommand]
    private async Task ProbarNotificacionAsync()
    {
        try
        {
            bool permitido =
                await _notificaciones.SolicitarPermisoAsync();

            if (!permitido)
            {
                await MostrarAlertaAsync(
                    "Permiso necesario",
                    "Activa las notificaciones de GlamGo " +
                    "en los ajustes de Android.");
                return;
            }

            await _notificaciones.MostrarAsync(
                "¡Hola desde GlamGo! 💗",
                "Las notificaciones locales están funcionando correctamente.");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Notificaciones", ex.Message);
        }
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    private static Task MostrarAlertaAsync(
        string titulo,
        string mensaje,
        string aceptar = "Aceptar")
    {
        var pagina = Shell.Current?.CurrentPage;

        if (pagina == null)
            return Task.CompletedTask;

        return pagina.DisplayAlertAsync(titulo, mensaje, aceptar);
    }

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
            return numero;

        if (valor.ValueKind == JsonValueKind.String &&
            int.TryParse(valor.GetString(), out int numeroTexto))
            return numeroTexto;

        return 0;
    }

    private static decimal LeerDecimal(
        JsonElement elemento, string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetDecimal(out decimal numero))
            return numero;

        if (valor.ValueKind == JsonValueKind.String &&
            decimal.TryParse(
                valor.GetString(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal numeroTexto))
            return numeroTexto;

        return 0;
    }
}
