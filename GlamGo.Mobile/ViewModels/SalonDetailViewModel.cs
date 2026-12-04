using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile.ViewModels;

public partial class SalonDetailViewModel : ObservableObject
{
    private readonly HttpClient _http;

    private int _negocioId;
    private int? _servicioSeleccionadoId;
    private bool _datosCargados;

    public ObservableCollection<ServicioSalon> Servicios { get; }
        = new();

    [ObservableProperty]
    private string nombreSalon = "Cargando negocio...";

    [ObservableProperty]
    private string descripcionSalon = "";

    [ObservableProperty]
    private bool mostrarDescripcionSalon;

    [ObservableProperty]
    private string ubicacionSalon = "";

    [ObservableProperty]
    private bool mostrarUbicacionSalon;

    [ObservableProperty]
    private string telefonoSalon = "";

    [ObservableProperty]
    private bool mostrarTelefonoSalon;

    [ObservableProperty]
    private string? imagenSalonUrl;

    [ObservableProperty]
    private bool mostrarImagenSalon;

    [ObservableProperty]
    private bool mostrarImagenPlaceholder = true;

    [ObservableProperty]
    private string cantidadServicios = "";

    [ObservableProperty]
    private bool cargando;

    [ObservableProperty]
    private bool mostrarServicios;

    [ObservableProperty]
    private bool mostrarVacio;

    [ObservableProperty]
    private string tituloVacio = "No hay servicios disponibles";

    [ObservableProperty]
    private string descripcionVacio =
        "Este negocio todavía no tiene servicios publicados.";

    [ObservableProperty]
    private string textoBotonReserva = "Reservar cita 💗";

    [ObservableProperty]
    private bool puedeReservar;

    public SalonDetailViewModel(HttpClient http)
    {
        _http = http;
    }

    // =========================================
    // RECIBIR ID DEL NEGOCIO
    // =========================================

    public void EstablecerNegocioId(int negocioId)
    {
        if (negocioId <= 0)
            return;

        if (_negocioId == negocioId)
            return;

        _negocioId = negocioId;
        _servicioSeleccionadoId = null;
        _datosCargados = false;

        NombreSalon = "Cargando negocio...";
        DescripcionSalon = "";
        MostrarDescripcionSalon = false;

        UbicacionSalon = "";
        MostrarUbicacionSalon = false;

        TelefonoSalon = "";
        MostrarTelefonoSalon = false;

        ImagenSalonUrl = null;
        MostrarImagenSalon = false;
        MostrarImagenPlaceholder = true;

        CantidadServicios = "";
        TextoBotonReserva = "Reservar cita 💗";
        PuedeReservar = false;

        MostrarServicios = false;
        MostrarVacio = false;

        Servicios.Clear();
    }

    // =========================================
    // INICIALIZAR PANTALLA
    // =========================================

    public async Task InicializarAsync()
    {
        if (_negocioId <= 0 ||
            _datosCargados ||
            Cargando)
        {
            return;
        }

        await CargarSalonAsync();
    }

    // =========================================
    // CARGAR NEGOCIO Y SERVICIOS
    // =========================================

    private async Task CargarSalonAsync()
    {
        Cargando = true;

        MostrarVacio = false;
        MostrarServicios = false;
        PuedeReservar = false;

        Servicios.Clear();

        try
        {
            await CargarInformacionNegocioAsync();
            await CargarServiciosAsync();

            _datosCargados = true;
        }
        catch
        {
            MostrarEstadoVacio(
                "No pudimos cargar los servicios",
                "Comprueba tu conexión a internet " +
                "e intenta abrir el salón nuevamente.");
        }
        finally
        {
            Cargando = false;
        }
    }

    // =========================================
    // INFORMACIÓN DEL NEGOCIO
    // =========================================

    private async Task CargarInformacionNegocioAsync()
    {
        using var respuesta = await _http.GetAsync(
            $"api/businesses/{_negocioId}");

        respuesta.EnsureSuccessStatusCode();

        using var documento = await respuesta.Content
            .ReadFromJsonAsync<JsonDocument>()
            ?? throw new InvalidOperationException(
                "La API devolvió una respuesta vacía.");

        var raiz = documento.RootElement;

        if (!RespuestaExitosa(raiz))
        {
            throw new InvalidOperationException(
                "La API no pudo obtener el negocio.");
        }

        var negocio = ObtenerPropiedad(raiz, "data");

        if (negocio.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                "La API devolvió un negocio inválido.");
        }

        NombreSalon =
            LeerTexto(negocio, "nombre") ?? "Salón";

        string descripcion =
            LeerTexto(negocio, "descripcion")
            ?? LeerTexto(negocio, "eslogan")
            ?? "";

        DescripcionSalon = descripcion;

        MostrarDescripcionSalon =
            !string.IsNullOrWhiteSpace(descripcion);

        string direccion =
            LeerTexto(negocio, "direccion") ?? "";

        string ciudad =
            LeerTexto(negocio, "ciudad") ?? "";

        string ubicacion = string.Join(
            ", ",
            new[] { direccion, ciudad }
                .Where(x => !string.IsNullOrWhiteSpace(x)));

        UbicacionSalon =
            string.IsNullOrWhiteSpace(ubicacion)
                ? ""
                : "📍 " + ubicacion;

        MostrarUbicacionSalon =
            !string.IsNullOrWhiteSpace(ubicacion);

        string telefono =
            LeerTexto(negocio, "telefono") ?? "";

        TelefonoSalon =
            string.IsNullOrWhiteSpace(telefono)
                ? ""
                : "📞 " + telefono;

        MostrarTelefonoSalon =
            !string.IsNullOrWhiteSpace(telefono);

        string? imagen =
            LeerTexto(negocio, "portada_url");

        if (string.IsNullOrWhiteSpace(imagen))
        {
            imagen = LeerTexto(negocio, "logo_url");
        }

        if (!string.IsNullOrWhiteSpace(imagen) &&
            Uri.TryCreate(
                imagen,
                UriKind.Absolute,
                out var urlImagen) &&
            (urlImagen.Scheme == Uri.UriSchemeHttps ||
             urlImagen.Scheme == Uri.UriSchemeHttp))
        {
            ImagenSalonUrl = urlImagen.ToString();
            MostrarImagenSalon = true;
            MostrarImagenPlaceholder = false;
        }
        else
        {
            ImagenSalonUrl = null;
            MostrarImagenSalon = false;
            MostrarImagenPlaceholder = true;
        }
    }

    // =========================================
    // SERVICIOS DEL NEGOCIO
    // =========================================

    private async Task CargarServiciosAsync()
    {
        using var respuesta = await _http.GetAsync(
            $"api/services/business/{_negocioId}");

        respuesta.EnsureSuccessStatusCode();

        using var documento = await respuesta.Content
            .ReadFromJsonAsync<JsonDocument>()
            ?? throw new InvalidOperationException(
                "La API devolvió una respuesta vacía.");

        var raiz = documento.RootElement;

        if (!RespuestaExitosa(raiz))
        {
            throw new InvalidOperationException(
                "No se pudieron obtener los servicios.");
        }

        var data = ObtenerPropiedad(raiz, "data");

        if (data.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                "La respuesta de servicios no es válida.");
        }

        var lista = ObtenerPropiedad(data, "servicios");

        if (lista.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                "La API no devolvió una lista de servicios.");
        }

        Servicios.Clear();

        foreach (var elemento in lista.EnumerateArray())
        {
            if (elemento.ValueKind != JsonValueKind.Object)
                continue;

            int id = LeerEntero(elemento, "id");

            if (id <= 0)
                continue;

            var servicio = new ServicioSalon
            {
                Id = id,

                Nombre =
                    LeerTexto(elemento, "nombre")
                    ?? "Servicio",

                Descripcion =
                    LeerTexto(elemento, "descripcion")
                    ?? "",

                Precio =
                    LeerDecimal(elemento, "precio"),

                DuracionMin =
                    LeerEntero(elemento, "duracion_min")
            };

            Servicios.Add(servicio);
        }

        CantidadServicios = Servicios.Count == 1
            ? "1 servicio"
            : $"{Servicios.Count} servicios";

        MostrarServicios = Servicios.Count > 0;

        if (Servicios.Count == 0)
        {
            MostrarEstadoVacio(
                "Sin servicios disponibles",
                "Este negocio todavía no tiene " +
                "servicios publicados.");
        }
        else
        {
            MostrarVacio = false;

            TextoBotonReserva =
                "Selecciona un servicio 💗";

            PuedeReservar = false;
        }
    }

    // =========================================
    // SELECCIONAR SERVICIO
    // =========================================

    [RelayCommand]
    private async Task SeleccionarServicioAsync(int servicioId)
    {
        var servicio = Servicios.FirstOrDefault(
            s => s.Id == servicioId);

        if (servicio == null)
            return;

        _servicioSeleccionadoId = servicioId;

        TextoBotonReserva =
            $"Continuar con {servicio.Nombre} 💗";

        PuedeReservar = true;

        await MostrarAlertaAsync(
            "Servicio seleccionado",
            $"{servicio.Nombre}\n" +
            $"{servicio.PrecioTexto}\n" +
            $"{servicio.DuracionTexto}\n\n" +
            "Presiona el botón inferior para continuar.");
    }

    // =========================================
    // CONTINUAR A RESERVACIÓN
    // =========================================

    [RelayCommand]
    private async Task ReservarAsync()
    {
        if (_negocioId <= 0 ||
            _servicioSeleccionadoId == null)
        {
            await MostrarAlertaAsync(
                "Selecciona un servicio",
                "Primero selecciona el servicio " +
                "que deseas reservar.");

            return;
        }

        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(BookingPage)}" +
                $"?negocioId={_negocioId}" +
                $"&servicioId={_servicioSeleccionadoId.Value}");
        }
        catch
        {
            await MostrarAlertaAsync(
                "Reservación",
                "No fue posible abrir " +
                "la pantalla de reservación.");
        }
    }

    // =========================================
    // VOLVER
    // =========================================

    [RelayCommand]
    private async Task VolverAsync()
    {
        try
        {
            await Shell.Current.GoToAsync("..");
        }
        catch
        {
            await MostrarAlertaAsync(
                "Navegación",
                "No fue posible regresar.");
        }
    }

    // =========================================
    // ESTADO VACÍO
    // =========================================

    private void MostrarEstadoVacio(
        string titulo,
        string descripcion)
    {
        MostrarServicios = false;
        MostrarVacio = true;

        TituloVacio = titulo;
        DescripcionVacio = descripcion;

        PuedeReservar = false;
    }

    // =========================================
    // FUNCIONES AUXILIARES PARA JSON
    // =========================================

    private static bool RespuestaExitosa(JsonElement raiz)
    {
        var exito = ObtenerPropiedad(raiz, "success");

        return exito.ValueKind == JsonValueKind.True;
    }

    private static JsonElement ObtenerPropiedad(
        JsonElement elemento,
        string nombre)
    {
        if (elemento.ValueKind == JsonValueKind.Object &&
            elemento.TryGetProperty(nombre, out var valor))
        {
            return valor;
        }

        return default;
    }

    private static string? LeerTexto(
        JsonElement elemento,
        string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.String)
            return valor.GetString();

        if (valor.ValueKind == JsonValueKind.Number)
            return valor.ToString();

        return null;
    }

    private static int LeerEntero(
        JsonElement elemento,
        string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.Number &&
            valor.TryGetInt32(out int numero))
        {
            return numero;
        }

        if (valor.ValueKind == JsonValueKind.String &&
            int.TryParse(
                valor.GetString(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out numero))
        {
            return numero;
        }

        return 0;
    }

    private static decimal LeerDecimal(
        JsonElement elemento,
        string nombre)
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
                out numero))
        {
            return numero;
        }

        return 0;
    }

    private static async Task MostrarAlertaAsync(
        string titulo,
        string mensaje)
    {
        if (Shell.Current != null)
        {
            await Shell.Current.DisplayAlertAsync(
                titulo,
                mensaje,
                "Aceptar");
        }
    }
}
