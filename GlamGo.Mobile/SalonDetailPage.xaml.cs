using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;


namespace GlamGo.Mobile;

public partial class SalonDetailPage : ContentPage, IQueryAttributable
{
    private static readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private int _negocioId;
    private int? _servicioSeleccionadoId;
    private bool _cargando;
    private bool _datosCargados;

    public ObservableCollection<ServicioSalon> Servicios { get; }
        = new();

    public SalonDetailPage()
    {
        InitializeComponent();

        BindingContext = this;
    }

    // ==========================================
    // RECIBIR ID DESDE HOMEPAGE
    // ==========================================

    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (!query.TryGetValue("negocioId", out var valor))
            return;

        string texto = Uri.UnescapeDataString(
            valor?.ToString() ?? "");

        if (int.TryParse(texto, out int id) && id > 0)
        {
            if (_negocioId != id)
            {
                _negocioId = id;
                _datosCargados = false;
                _servicioSeleccionadoId = null;
            }
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_negocioId <= 0 || _datosCargados || _cargando)
            return;

        await CargarSalonAsync();
    }

    // ==========================================
    // CARGAR NEGOCIO Y SERVICIOS
    // ==========================================

    private async Task CargarSalonAsync()
    {
        _cargando = true;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        EmptyServicesCard.IsVisible = false;
        ServicesList.IsVisible = false;
        BookButton.IsEnabled = false;

        Servicios.Clear();

        try
        {
            await CargarInformacionNegocioAsync();

            await CargarServiciosAsync();

            _datosCargados = true;
        }
        catch (Exception)
        {
            MostrarEstadoVacio(
                "No pudimos cargar los servicios",
                "Comprueba tu conexión a internet " +
                "e intenta abrir el salón nuevamente.");
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;

            _cargando = false;
        }
    }

    // ==========================================
    // CONSULTAR INFORMACIÓN DEL NEGOCIO
    // ==========================================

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
                "La API no pudo obtener el negocio.");

        var negocio = ObtenerPropiedad(raiz, "data");

        if (negocio.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException(
                "La API devolvió un negocio inválido.");

        SalonNameLabel.Text =
            LeerTexto(negocio, "nombre") ?? "Salón";

        string descripcion =
            LeerTexto(negocio, "descripcion")
            ?? LeerTexto(negocio, "eslogan")
            ?? "";

        SalonDescriptionLabel.Text = descripcion;

        SalonDescriptionLabel.IsVisible =
            !string.IsNullOrWhiteSpace(descripcion);

        string direccion =
            LeerTexto(negocio, "direccion") ?? "";

        string ciudad =
            LeerTexto(negocio, "ciudad") ?? "";

        string ubicacion = string.Join(
            ", ",
            new[] { direccion, ciudad }
                .Where(x => !string.IsNullOrWhiteSpace(x)));

        SalonLocationLabel.Text =
            string.IsNullOrWhiteSpace(ubicacion)
                ? ""
                : "📍 " + ubicacion;

        SalonLocationLabel.IsVisible =
            !string.IsNullOrWhiteSpace(ubicacion);

        string telefono =
            LeerTexto(negocio, "telefono") ?? "";

        SalonPhoneLabel.Text =
            string.IsNullOrWhiteSpace(telefono)
                ? ""
                : "📞 " + telefono;

        SalonPhoneLabel.IsVisible =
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
            SalonImage.Source =
                ImageSource.FromUri(urlImagen);

            SalonImage.IsVisible = true;
            ImagePlaceholder.IsVisible = false;
        }
        else
        {
            SalonImage.IsVisible = false;
            ImagePlaceholder.IsVisible = true;
        }
    }

    // ==========================================
    // CONSULTAR SERVICIOS DEL NEGOCIO
    // ==========================================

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

        if (data.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException(
                "La respuesta de servicios no es válida.");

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

        ServicesCountLabel.Text =
            Servicios.Count == 1
                ? "1 servicio"
                : $"{Servicios.Count} servicios";

        ServicesList.IsVisible = Servicios.Count > 0;

        if (Servicios.Count == 0)
        {
            MostrarEstadoVacio(
                "Sin servicios disponibles",
                "Este negocio todavía no tiene " +
                "servicios publicados.");
        }
        else
        {
            EmptyServicesCard.IsVisible = false;

            // Primero debe seleccionar un servicio.
            BookButton.Text = "Selecciona un servicio 💗";
            BookButton.IsEnabled = false;
        }
    }

    // ==========================================
    // SELECCIONAR SERVICIO
    // ==========================================

    private async void OnServiceBookClicked(
        object? sender,
        EventArgs e)
    {
        if (sender is not Button boton ||
            boton.CommandParameter == null)
        {
            return;
        }

        if (!int.TryParse(
            boton.CommandParameter.ToString(),
            out int servicioId))
        {
            return;
        }

        var servicio = Servicios.FirstOrDefault(
            s => s.Id == servicioId);

        if (servicio == null)
            return;

        _servicioSeleccionadoId = servicioId;

        BookButton.Text =
            $"Continuar con {servicio.Nombre} 💗";

        BookButton.IsEnabled = true;

        await DisplayAlertAsync(
            "Servicio seleccionado",
            $"{servicio.Nombre}\n" +
            $"{servicio.PrecioTexto}\n" +
            $"{servicio.DuracionTexto}\n\n" +
            "Presiona el botón inferior para continuar.",
            "Aceptar");
    }

    // ==========================================
    // IR A RESERVACIÓN
    // ==========================================

    private async void OnBookClicked(
        object? sender,
        EventArgs e)
    {
        if (_negocioId <= 0 ||
            _servicioSeleccionadoId == null)
        {
            await DisplayAlertAsync(
                "Selecciona un servicio",
                "Primero selecciona el servicio " +
                "que deseas reservar.",
                "Aceptar");

            return;
        }

        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(BookingPage)}" +
                $"?negocioId={_negocioId}" +
                $"&servicioId={_servicioSeleccionadoId.Value}");
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                "Reservación",
                "No fue posible abrir " +
                "la pantalla de reservación.",
                "Aceptar");
        }
    }

    // ==========================================
    // REGRESAR
    // ==========================================

    private async void OnBackTapped(
        object? sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    // ==========================================
    // ESTADO VACÍO
    // ==========================================

    private void MostrarEstadoVacio(
        string titulo,
        string descripcion)
    {
        ServicesList.IsVisible = false;

        EmptyServicesCard.IsVisible = true;

        EmptyServicesTitle.Text = titulo;
        EmptyServicesDescription.Text = descripcion;

        BookButton.IsEnabled = false;
    }

    // ==========================================
    // FUNCIONES AUXILIARES PARA JSON
    // ==========================================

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
}

// ==========================================
// MODELO PARA MOSTRAR SERVICIOS
// ==========================================

public class ServicioSalon
{
    public int Id { get; set; }

    public string Nombre { get; set; } = "";

    public string Descripcion { get; set; } = "";

    public decimal Precio { get; set; }

    public int DuracionMin { get; set; }

    public string PrecioTexto =>
        Precio.ToString(
            "C2",
            CultureInfo.GetCultureInfo("es-MX"));

    public string DuracionTexto =>
        $"Duración: {DuracionMin} minutos";

    public bool TieneDescripcion =>
        !string.IsNullOrWhiteSpace(Descripcion);
}
