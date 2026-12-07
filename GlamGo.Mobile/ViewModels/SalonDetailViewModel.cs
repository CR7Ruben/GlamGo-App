using System;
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

    public ObservableCollection<ServicioSalon> Servicios { get; } = new();
    public ObservableCollection<FotoTrabajoSalon> FotosTrabajos { get; } = new();
    public ObservableCollection<ResenaPublicaSalon> Resenas { get; } = new();

    [ObservableProperty] private string nombreSalon = "Cargando negocio...";
    [ObservableProperty] private string descripcionSalon = "";
    [ObservableProperty] private bool mostrarDescripcionSalon;
    [ObservableProperty] private string ubicacionSalon = "";
    [ObservableProperty] private bool mostrarUbicacionSalon;
    [ObservableProperty] private string telefonoSalon = "";
    [ObservableProperty] private bool mostrarTelefonoSalon;
    [ObservableProperty] private string? imagenSalonUrl;
    [ObservableProperty] private bool mostrarImagenSalon;
    [ObservableProperty] private bool mostrarImagenPlaceholder = true;
    [ObservableProperty] private string cantidadServicios = "";
    [ObservableProperty] private bool cargando;
    [ObservableProperty] private bool mostrarServicios;
    [ObservableProperty] private bool mostrarVacio;
    [ObservableProperty] private string tituloVacio = "No hay servicios disponibles";
    [ObservableProperty] private string descripcionVacio =
        "Este negocio todavía no tiene servicios publicados.";
    [ObservableProperty] private string textoBotonReserva = "Reservar cita 💗";
    [ObservableProperty] private bool puedeReservar;

    [ObservableProperty] private bool mostrarFotosTrabajos;
    [ObservableProperty] private bool mostrarResenas;
    [ObservableProperty] private string calificacionGeneral = "Sin calificaciones";
    [ObservableProperty] private string mensajeFotos = "Este negocio aún no tiene fotografías.";
    [ObservableProperty] private string mensajeResenas = "Este negocio aún no tiene reseñas.";

    public SalonDetailViewModel(HttpClient http)
    {
        _http = http;
    }

    public void EstablecerNegocioId(int negocioId)
    {
        if (negocioId <= 0 || _negocioId == negocioId)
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
        FotosTrabajos.Clear();
        Resenas.Clear();

        MostrarFotosTrabajos = false;
        MostrarResenas = false;
        CalificacionGeneral = "Sin calificaciones";
        MensajeFotos = "Este negocio aún no tiene fotografías.";
        MensajeResenas = "Este negocio aún no tiene reseñas.";
    }

    public async Task InicializarAsync()
    {
        if (_negocioId <= 0 || _datosCargados || Cargando)
            return;

        await CargarSalonAsync();
    }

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

            // Las fotografías y reseñas no bloquean las reservaciones.
            await Task.WhenAll(
                CargarFotosTrabajosAsync(),
                CargarResenasAsync(),
                CargarResumenResenasAsync());

            _datosCargados = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Error cargando salón: {ex}");

            MostrarEstadoVacio(
                "No pudimos cargar los servicios",
                "Comprueba tu conexión a internet e intenta abrir el salón nuevamente.");
        }
        finally
        {
            Cargando = false;
        }
    }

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
            throw new InvalidOperationException(
                "No se pudo obtener el negocio.");

        var negocio = ObtenerPropiedad(raiz, "data");

        if (negocio.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException(
                "La API devolvió un negocio inválido.");

        NombreSalon = LeerTexto(negocio, "nombre") ?? "Salón";

        DescripcionSalon =
            LeerTexto(negocio, "descripcion")
            ?? LeerTexto(negocio, "eslogan")
            ?? "";

        MostrarDescripcionSalon =
            !string.IsNullOrWhiteSpace(DescripcionSalon);

        string direccion = LeerTexto(negocio, "direccion") ?? "";
        string ciudad = LeerTexto(negocio, "ciudad") ?? "";

        string ubicacion = string.Join(
            ", ",
            new[] { direccion, ciudad }
                .Where(x => !string.IsNullOrWhiteSpace(x)));

        UbicacionSalon = string.IsNullOrWhiteSpace(ubicacion)
            ? ""
            : "📍 " + ubicacion;

        MostrarUbicacionSalon =
            !string.IsNullOrWhiteSpace(ubicacion);

        string telefono = LeerTexto(negocio, "telefono") ?? "";

        TelefonoSalon = string.IsNullOrWhiteSpace(telefono)
            ? ""
            : "📞 " + telefono;

        MostrarTelefonoSalon =
            !string.IsNullOrWhiteSpace(telefono);

        string? imagen =
            LeerTexto(negocio, "portada_url")
            ?? LeerTexto(negocio, "logo_url");

        if (Uri.TryCreate(imagen, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps
                || uri.Scheme == Uri.UriSchemeHttp))
        {
            ImagenSalonUrl = uri.ToString();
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
            throw new InvalidOperationException(
                "No se pudieron obtener los servicios.");

        var data = ObtenerPropiedad(raiz, "data");
        var lista = ObtenerPropiedad(data, "servicios");

        if (lista.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException(
                "La API no devolvió una lista de servicios.");

        Servicios.Clear();

        foreach (var elemento in lista.EnumerateArray())
        {
            if (elemento.ValueKind != JsonValueKind.Object)
                continue;

            int id = LeerEntero(elemento, "id");

            if (id <= 0)
                continue;


    string? imagenUrl = LeerTexto(elemento, "imagen_url");

    if (!Uri.TryCreate(imagenUrl, UriKind.Absolute, out var uri)
        || (uri.Scheme != Uri.UriSchemeHttps
            && uri.Scheme != Uri.UriSchemeHttp))
    {
        imagenUrl = null;
    }

    Servicios.Add(new ServicioSalon
    {
        Id = id,
        Nombre = LeerTexto(elemento, "nombre") ?? "Servicio",
        Descripcion = LeerTexto(elemento, "descripcion") ?? "",
        Precio = LeerDecimal(elemento, "precio"),
        DuracionMin = LeerEntero(elemento, "duracion_min"),
        ImagenUrl = imagenUrl
    });

        }

        CantidadServicios = Servicios.Count == 1
            ? "1 servicio"
            : $"{Servicios.Count} servicios";

        MostrarServicios = Servicios.Count > 0;

        if (Servicios.Count == 0)
        {
            MostrarEstadoVacio(
                "Sin servicios disponibles",
                "Este negocio todavía no tiene servicios publicados.");
        }
        else
        {
            MostrarVacio = false;
            TextoBotonReserva = "Selecciona un servicio 💗";
            PuedeReservar = false;
        }
    }

    private async Task CargarFotosTrabajosAsync()
    {
        try
        {
            using var respuesta = await _http.GetAsync(
                $"api/businesses/{_negocioId}/fotos");

            respuesta.EnsureSuccessStatusCode();

            using var documento = await respuesta.Content
                .ReadFromJsonAsync<JsonDocument>()
                ?? throw new InvalidOperationException(
                    "Respuesta vacía de fotografías.");

            var data = ObtenerPropiedad(documento.RootElement, "data");
            var fotos = ObtenerPropiedad(data, "fotos");

            FotosTrabajos.Clear();

            if (fotos.ValueKind == JsonValueKind.Array)
            {
                foreach (var foto in fotos.EnumerateArray())
                {
                    var url = LeerTexto(foto, "imagen_url");

                    if (!Uri.TryCreate(
                        url, UriKind.Absolute, out var uri))
                        continue;

                    if (uri.Scheme != Uri.UriSchemeHttps
                        && uri.Scheme != Uri.UriSchemeHttp)
                        continue;

                    FotosTrabajos.Add(new FotoTrabajoSalon
                    {
                        ImagenUrl = uri.ToString(),
                        Descripcion =
                            LeerTexto(foto, "descripcion") ?? ""
                    });
                }
            }

            MostrarFotosTrabajos = FotosTrabajos.Count > 0;

            MensajeFotos = MostrarFotosTrabajos
                ? ""
                : "Este negocio aún no tiene fotografías.";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Error cargando galería: {ex.Message}");

            MostrarFotosTrabajos = false;
            MensajeFotos = "No fue posible cargar las fotografías.";
        }
    }

    private async Task CargarResenasAsync()
    {
        try
        {
            using var respuesta = await _http.GetAsync(
                $"api/reviews/business/{_negocioId}");

            respuesta.EnsureSuccessStatusCode();

            using var documento = await respuesta.Content
                .ReadFromJsonAsync<JsonDocument>()
                ?? throw new InvalidOperationException(
                    "Respuesta vacía de reseñas.");

            var lista = ObtenerPropiedad(
                documento.RootElement, "data");

            Resenas.Clear();

            if (lista.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in lista.EnumerateArray())
                {
                    int estrellas = Math.Clamp(
                        LeerEntero(item, "calificacion"), 0, 5);

                    string respuestaNegocio =
                        LeerTexto(item, "respuesta") ?? "";

                    Resenas.Add(new ResenaPublicaSalon
                    {
                        Cliente =
                            LeerTexto(item, "cliente_nombre")
                            ?? "Cliente",

                        Estrellas =
                            new string('★', estrellas)
                            + new string('☆', 5 - estrellas),

                        Comentario =
                            LeerTexto(item, "comentario") ?? "",

                        Respuesta = respuestaNegocio,

                        TieneRespuesta =
                            !string.IsNullOrWhiteSpace(respuestaNegocio),

                        Fecha = FormatearFecha(
                            LeerTexto(item, "creado_en"))
                    });
                }
            }

            MostrarResenas = Resenas.Count > 0;

            MensajeResenas = MostrarResenas
                ? ""
                : "Este negocio aún no tiene reseñas.";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Error cargando reseñas: {ex.Message}");

            MostrarResenas = false;
            MensajeResenas = "No fue posible cargar las reseñas.";
        }
    }

    private async Task CargarResumenResenasAsync()
    {
        try
        {
            using var respuesta = await _http.GetAsync(
                $"api/reviews/business/{_negocioId}/summary");

            respuesta.EnsureSuccessStatusCode();

            using var documento = await respuesta.Content
                .ReadFromJsonAsync<JsonDocument>()
                ?? throw new InvalidOperationException(
                    "Respuesta vacía del resumen.");

            var data = ObtenerPropiedad(
                documento.RootElement, "data");

            int total = LeerEntero(data, "total_resenas");

            decimal promedio = LeerDecimal(
                data, "calificacion_promedio");

            CalificacionGeneral = total > 0
                ? $"★ {promedio.ToString("0.0", CultureInfo.CurrentCulture)} / 5 · {total} reseña{(total == 1 ? "" : "s")}"
                : "Sin calificaciones todavía";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Error cargando calificación: {ex.Message}");

            CalificacionGeneral = "Calificación no disponible";
        }
    }

    private static string FormatearFecha(string? valor)
    {
        if (DateTimeOffset.TryParse(
            valor,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var fecha))
        {
            return fecha.ToLocalTime().ToString(
                "dd/MM/yyyy", CultureInfo.CurrentCulture);
        }

        return "";
    }


    [RelayCommand]
    private Task SeleccionarServicioAsync(int servicioId)
    {
        var servicio = Servicios.FirstOrDefault(
            s => s.Id == servicioId);

        if (servicio == null)
            return Task.CompletedTask;

        _servicioSeleccionadoId = servicioId;

        TextoBotonReserva =
            $"Reservar {servicio.Nombre} · {servicio.PrecioTexto}";

        PuedeReservar = true;

        return Task.CompletedTask;
    }


    [RelayCommand]
    private async Task ReservarAsync()
    {
        if (_negocioId <= 0 || _servicioSeleccionadoId == null)
        {
            await MostrarAlertaAsync(
                "Selecciona un servicio",
                "Primero selecciona el servicio que deseas reservar.");

            return;
        }

        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(BookingPage)}" +
                $"?negocioId={_negocioId}" +
                $"&servicioId={_servicioSeleccionadoId.Value}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Error abriendo reservación: {ex.Message}");

            await MostrarAlertaAsync(
                "Reservación",
                "No fue posible abrir la pantalla de reservación.");
        }
    }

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

    private void MostrarEstadoVacio(
        string titulo, string descripcion)
    {
        MostrarServicios = false;
        MostrarVacio = true;
        TituloVacio = titulo;
        DescripcionVacio = descripcion;
        PuedeReservar = false;
    }

    private static bool RespuestaExitosa(JsonElement raiz)
    {
        return ObtenerPropiedad(raiz, "success").ValueKind
            == JsonValueKind.True;
    }

    private static JsonElement ObtenerPropiedad(
        JsonElement elemento, string nombre)
    {
        if (elemento.ValueKind == JsonValueKind.Object
            && elemento.TryGetProperty(nombre, out var valor))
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

        if (valor.ValueKind == JsonValueKind.Number
            && valor.TryGetInt32(out int numero))
        {
            return numero;
        }

        if (valor.ValueKind == JsonValueKind.String
            && int.TryParse(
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
        JsonElement elemento, string nombre)
    {
        var valor = ObtenerPropiedad(elemento, nombre);

        if (valor.ValueKind == JsonValueKind.Number
            && valor.TryGetDecimal(out decimal numero))
        {
            return numero;
        }

        if (valor.ValueKind == JsonValueKind.String
            && decimal.TryParse(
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
        string titulo, string mensaje)
    {
        if (Shell.Current != null)
        {
            await Shell.Current.DisplayAlertAsync(
                titulo, mensaje, "Aceptar");
        }
    }
}

public class FotoTrabajoSalon
{
    public string ImagenUrl { get; set; } = "";
    public string Descripcion { get; set; } = "";
}

public class ResenaPublicaSalon
{
    public string Cliente { get; set; } = "";
    public string Estrellas { get; set; } = "";
    public string Comentario { get; set; } = "";
    public string Respuesta { get; set; } = "";
    public bool TieneRespuesta { get; set; }
    public string Fecha { get; set; } = "";
}
