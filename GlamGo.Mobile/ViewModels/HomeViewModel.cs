using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly ApiService _api;
    private readonly FavoritosService _favoritos;

    private List<Categoria> _categorias = new();
    private HashSet<int> _idsFavoritos = new();

    private string _categoriaSeleccionada = "";
    private CancellationTokenSource? _busquedaCancelacion;
    private int _numeroConsulta;

    private bool _inicializado;
    private bool _cambiandoFavorito;
    private bool _suprimirBusqueda;

    public ObservableCollection<NegocioTarjeta> Negocios { get; }
        = new();

    [ObservableProperty]
    private string textoBusqueda = "";

    [ObservableProperty]
    private bool cargando;

    [ObservableProperty]
    private bool mostrarNegocios;

    [ObservableProperty]
    private bool mostrarVacio = true;

    [ObservableProperty]
    private bool mostrarEstadoBusqueda;

    [ObservableProperty]
    private string estadoBusqueda = "";

    [ObservableProperty]
    private string tituloVacio =
        "Próximamente, salones para ti";

    [ObservableProperty]
    private string descripcionVacio =
        "Aquí aparecerán los negocios disponibles.";

    public HomeViewModel(
        ApiService api,
        FavoritosService favoritos)
    {
        _api = api;
        _favoritos = favoritos;
    }

    // =====================================
    // INICIALIZACIÓN
    // =====================================

    public async Task InicializarAsync()
    {
        if (_inicializado)
        {
            await CargarFavoritosAsync();
            return;
        }

        _inicializado = true;

        await CargarFavoritosAsync();

        try
        {
            _categorias = await _api.ObtenerCategoriasAsync();
        }
        catch
        {
            _categorias = new List<Categoria>();
        }

        await ActualizarNegociosAsync();
    }

    // =====================================
    // BÚSQUEDA AUTOMÁTICA
    // =====================================

    partial void OnTextoBusquedaChanged(string value)
    {
        if (_suprimirBusqueda)
            return;

        _ = BuscarConEsperaAsync();
    }

    private async Task BuscarConEsperaAsync()
    {
        _busquedaCancelacion?.Cancel();

        var cancelacion = new CancellationTokenSource();
        _busquedaCancelacion = cancelacion;

        try
        {
            await Task.Delay(350, cancelacion.Token);

            if (!cancelacion.IsCancellationRequested)
                await ActualizarNegociosAsync();
        }
        catch (OperationCanceledException)
        {
            // Se escribió una nueva búsqueda.
        }
        finally
        {
            if (ReferenceEquals(_busquedaCancelacion, cancelacion))
                _busquedaCancelacion = null;

            cancelacion.Dispose();
        }
    }

    // =====================================
    // CONSULTAR NEGOCIOS
    // =====================================

    private async Task ActualizarNegociosAsync()
    {
        int consultaActual = ++_numeroConsulta;

        string texto = TextoBusqueda?.Trim() ?? "";
        string categoria = _categoriaSeleccionada;

        Cargando = true;
        MostrarNegocios = false;
        MostrarVacio = false;

        try
        {
            List<Negocio> resultados;

            if (string.IsNullOrWhiteSpace(texto) &&
                string.IsNullOrWhiteSpace(categoria))
            {
                resultados = await _api.ObtenerNegociosAsync();
            }
            else
            {
                int? categoriaId = null;

                if (!string.IsNullOrWhiteSpace(categoria))
                {
                    var encontrada = _categorias.FirstOrDefault(
                        c => Normalizar(c.Nombre) ==
                             Normalizar(categoria));

                    if (encontrada == null)
                    {
                        if (consultaActual != _numeroConsulta)
                            return;

                        EstablecerVacio(
                            "Categoría no disponible",
                            $"No encontramos la categoría {categoria}.");

                        return;
                    }

                    categoriaId = encontrada.Id;
                }

                resultados = await _api.BuscarNegociosAsync(
                    texto,
                    categoriaId);
            }

            if (consultaActual != _numeroConsulta)
                return;

            Negocios.Clear();

            foreach (var negocio in resultados)
            {
                var tarjeta = new NegocioTarjeta(negocio)
                {
                    EsFavorito = _idsFavoritos.Contains(negocio.Id)
                };

                Negocios.Add(tarjeta);
            }

            MostrarNegocios = Negocios.Count > 0;
            MostrarVacio = Negocios.Count == 0;

            if (Negocios.Count == 0)
            {
                EstablecerVacio(
                    "No encontramos negocios",
                    "Prueba otra búsqueda o categoría. " +
                    "También puede que aún no haya negocios registrados.");
            }

            bool hayFiltro =
                !string.IsNullOrWhiteSpace(texto) ||
                !string.IsNullOrWhiteSpace(categoria);

            MostrarEstadoBusqueda = hayFiltro;

            EstadoBusqueda = Negocios.Count == 1
                ? "1 negocio encontrado"
                : $"{Negocios.Count} negocios encontrados";
        }
        catch (Exception ex) when (
            ex is HttpRequestException or
            TaskCanceledException or
            JsonException or
            InvalidOperationException)
        {
            if (consultaActual != _numeroConsulta)
                return;

            EstablecerVacio(
                "No pudimos cargar los negocios",
                "Revisa tu conexión a internet e inténtalo de nuevo.");
        }
        catch
        {
            if (consultaActual != _numeroConsulta)
                return;

            EstablecerVacio(
                "Ocurrió un problema",
                "No se pudo consultar el catálogo.");
        }
        finally
        {
            if (consultaActual == _numeroConsulta)
                Cargando = false;
        }
    }

    private void EstablecerVacio(
        string titulo,
        string descripcion)
    {
        Negocios.Clear();

        MostrarNegocios = false;
        MostrarVacio = true;

        TituloVacio = titulo;
        DescripcionVacio = descripcion;

        MostrarEstadoBusqueda = false;
    }

    // =====================================
    // CATEGORÍAS
    // =====================================

    [RelayCommand]
    private async Task SeleccionarCategoriaAsync(string? categoria)
    {
        if (string.IsNullOrWhiteSpace(categoria))
            return;

        _categoriaSeleccionada =
            Normalizar(_categoriaSeleccionada) ==
            Normalizar(categoria)
                ? ""
                : categoria;

        LimpiarBusqueda();

        await ActualizarNegociosAsync();
    }

    [RelayCommand]
    private async Task ExplorarAsync()
    {
        _categoriaSeleccionada = "";

        LimpiarBusqueda();

        await ActualizarNegociosAsync();
    }

    private void LimpiarBusqueda()
    {
        _busquedaCancelacion?.Cancel();

        // Evita una segunda consulta automática
        // cuando limpiamos el Entry.
        _suprimirBusqueda = true;

        try
        {
            TextoBusqueda = "";
        }
        finally
        {
            _suprimirBusqueda = false;
        }
    }

    private static string Normalizar(string? valor)
    {
        string texto = (valor ?? "")
            .Trim()
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        var caracteres = texto.Where(
            c => CharUnicodeInfo.GetUnicodeCategory(c)
                 != UnicodeCategory.NonSpacingMark);

        return new string(caracteres.ToArray())
            .Normalize(NormalizationForm.FormC);
    }

    // =====================================
    // FAVORITOS
    // =====================================

    private async Task CargarFavoritosAsync()
    {
        try
        {
            var favoritos = await _favoritos.ObtenerAsync();

            _idsFavoritos = favoritos
                .Select(f => f.NegocioId)
                .ToHashSet();

            foreach (var negocio in Negocios)
            {
                negocio.EsFavorito =
                    _idsFavoritos.Contains(negocio.Id);
            }
        }
        catch
        {
            // Un error de favoritos no bloquea
            // el catálogo de salones.
        }
    }

    [RelayCommand]
    private async Task CambiarFavoritoAsync(int negocioId)
    {
        if (_cambiandoFavorito)
            return;

        var negocio = Negocios.FirstOrDefault(
            n => n.Id == negocioId);

        if (negocio == null)
            return;

        _cambiandoFavorito = true;

        try
        {
            if (negocio.EsFavorito)
            {
                await _favoritos.QuitarAsync(negocioId);

                _idsFavoritos.Remove(negocioId);
                negocio.EsFavorito = false;
            }
            else
            {
                await _favoritos.AgregarAsync(negocioId);

                _idsFavoritos.Add(negocioId);
                negocio.EsFavorito = true;
            }
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Favoritos",
                ex.Message);

            await CargarFavoritosAsync();
        }
        finally
        {
            _cambiandoFavorito = false;
        }
    }

    [RelayCommand]
    private async Task AbrirFavoritosAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(FavoritesPage));
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Mis favoritos",
                ex.Message);
        }
    }

    // =====================================
    // VER SERVICIOS
    // =====================================

    [RelayCommand]
    private async Task VerServiciosAsync(int negocioId)
    {
        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(SalonDetailPage)}?negocioId={negocioId}");
        }
        catch
        {
            await MostrarAlertaAsync(
                "Servicios",
                "No fue posible abrir los detalles del salón.");
        }
    }

    // =====================================
    // MIS CITAS
    // =====================================

    [RelayCommand]
    private async Task AbrirMisCitasAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(MyAppointmentsPage));
        }
        catch
        {
            await MostrarAlertaAsync(
                "Mis citas",
                "No fue posible abrir la pantalla de citas.");
        }
    }

    // =====================================
    // MI CUENTA
    // =====================================

    [RelayCommand]
    private async Task AbrirMiCuentaAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(AccountPage));
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Mi cuenta",
                ex.Message);
        }
    }

    // =====================================
    // NOTIFICACIONES
    // =====================================

    [RelayCommand]
    private async Task MostrarNotificacionesAsync()
    {
        await MostrarAlertaAsync(
            "Notificaciones",
            "Próximamente podrás consultar " +
            "las novedades de tus reservaciones.");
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
