using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
    private readonly BusquedaNegociosService _busqueda;

    private HashSet<int> _idsFavoritos = new();
    private int? _categoriaId;

    private CancellationTokenSource? _cancelacion;
    private int _numeroConsulta;

    private bool _inicializado;
    private bool _suprimirBusqueda;
    private bool _cambiandoFavorito;

    public ObservableCollection<NegocioTarjeta> Negocios { get; }
        = new();

    public ObservableCollection<Categoria> Categorias { get; }
        = new();

    public List<string> OpcionesOrden { get; } = new()
    {
        "Nombre",
        "Mejor calificación"
    };

    public List<string> OpcionesCalificacion { get; } = new()
    {
        "Todas",
        "4+ estrellas",
        "4.5+ estrellas"
    };

    [ObservableProperty]
    private string textoBusqueda = "";

    [ObservableProperty]
    private string ordenSeleccionado = "Nombre";

    [ObservableProperty]
    private string calificacionSeleccionada = "Todas";

    [ObservableProperty]
    private bool mostrarFiltros;

    [ObservableProperty]
    private bool cargando;

    [ObservableProperty]
    private bool mostrarNegocios;

    [ObservableProperty]
    private bool mostrarVacio;

    [ObservableProperty]
    private string tituloVacio = "";

    [ObservableProperty]
    private string descripcionVacio = "";

    [ObservableProperty]
    private string estadoBusqueda = "";

    [ObservableProperty]
    private string avisoFiltros = "";

    [ObservableProperty]
    private bool mostrarEstadoBusqueda;

    [ObservableProperty]
    private string categoriaActual = "Todas las categorías";

    public HomeViewModel(
        ApiService api,
        FavoritosService favoritos)
    {
        _api = api;
        _favoritos = favoritos;
        _busqueda = new BusquedaNegociosService();
    }

    // INICIALIZACIÓN

    public async Task InicializarAsync()
    {
        if (!_inicializado)
        {
            _inicializado = true;

            try
            {
                var categorias =
                    await _api.ObtenerCategoriasAsync();

                Categorias.Clear();

                foreach (var categoria in categorias)
                    Categorias.Add(categoria);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Error de categorías: " + ex);
            }
        }

        await CargarFavoritosAsync();
        await ActualizarNegociosAsync();
    }

    // BÚSQUEDA

    partial void OnTextoBusquedaChanged(string value)
    {
        if (!_suprimirBusqueda)
            _ = BuscarConEsperaAsync();
    }

    private async Task BuscarConEsperaAsync()
    {
        _cancelacion?.Cancel();

        var actual = new CancellationTokenSource();
        _cancelacion = actual;

        try
        {
            await Task.Delay(400, actual.Token);

            if (!actual.IsCancellationRequested)
                await ActualizarNegociosAsync();
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (ReferenceEquals(_cancelacion, actual))
                _cancelacion = null;

            actual.Dispose();
        }
    }

    // FILTROS

    [RelayCommand]
    private void AlternarFiltros()
    {
        MostrarFiltros = !MostrarFiltros;
    }

    partial void OnOrdenSeleccionadoChanged(string value)
    {
        if (_inicializado)
            _ = ActualizarNegociosAsync();
    }

    partial void OnCalificacionSeleccionadaChanged(string value)
    {
        if (_inicializado)
            _ = ActualizarNegociosAsync();
    }

    [RelayCommand]
    private async Task LimpiarFiltrosAsync()
    {
        _inicializado = false;

        OrdenSeleccionado = "Nombre";
        CalificacionSeleccionada = "Todas";

        _inicializado = true;

        await ActualizarNegociosAsync();
    }

    [RelayCommand]
    private async Task SeleccionarCategoriaAsync(int categoriaId)
    {
        if (_categoriaId == categoriaId)
        {
            _categoriaId = null;
            CategoriaActual = "Todas las categorías";
        }
        else
        {
            _categoriaId = categoriaId;

            var categoria = Categorias.FirstOrDefault(
                c => c.Id == categoriaId);

            CategoriaActual = categoria?.Nombre
                ?? "Categoría seleccionada";
        }

        await ActualizarNegociosAsync();
    }

    [RelayCommand]
    private async Task ExplorarAsync()
    {
        _cancelacion?.Cancel();

        _suprimirBusqueda = true;
        TextoBusqueda = "";
        _suprimirBusqueda = false;

        _categoriaId = null;
        CategoriaActual = "Todas las categorías";

        _inicializado = false;
        OrdenSeleccionado = "Nombre";
        CalificacionSeleccionada = "Todas";
        _inicializado = true;

        await ActualizarNegociosAsync();
    }

    // CONSULTAR NEGOCIOS

    private async Task ActualizarNegociosAsync()
    {
        int consultaActual = ++_numeroConsulta;

        Cargando = true;
        MostrarNegocios = false;
        MostrarVacio = false;

        try
        {
            string ordenApi =
                OrdenSeleccionado == "Mejor calificación"
                    ? "calificacion"
                    : "nombre";

            var resultados = await _busqueda.BuscarAsync(
                TextoBusqueda?.Trim() ?? "",
                _categoriaId,
                ordenApi);

            if (consultaActual != _numeroConsulta)
                return;

            double minimo = CalificacionSeleccionada switch
            {
                "4+ estrellas" => 4.0,
                "4.5+ estrellas" => 4.5,
                _ => 0.0
            };

            IEnumerable<Negocio> filtrados = resultados;

            if (minimo > 0)
            {
                filtrados = filtrados.Where(n =>
                    n.CalificacionPromedio.HasValue &&
                    n.TotalResenas.GetValueOrDefault() > 0 &&
                    n.CalificacionPromedio.Value >= minimo);
            }

            if (OrdenSeleccionado == "Mejor calificación")
            {
                filtrados = filtrados
                    .OrderByDescending(n =>
                        n.CalificacionPromedio ?? 0)
                    .ThenByDescending(n =>
                        n.TotalResenas ?? 0)
                    .ThenBy(n => n.Nombre);
            }
            else
            {
                filtrados = filtrados.OrderBy(n => n.Nombre);
            }

            Negocios.Clear();

            foreach (var negocio in filtrados)
            {
                Negocios.Add(new NegocioTarjeta(negocio)
                {
                    EsFavorito =
                        _idsFavoritos.Contains(negocio.Id)
                });
            }

            MostrarNegocios = Negocios.Count > 0;
            MostrarVacio = Negocios.Count == 0;

            if (Negocios.Count == 0)
            {
                EstablecerVacio(
                    "No encontramos resultados",
                    "Prueba con otro nombre, categoría o calificación.");
            }

            bool hayFiltros =
                !string.IsNullOrWhiteSpace(TextoBusqueda) ||
                _categoriaId.HasValue ||
                OrdenSeleccionado != "Nombre" ||
                CalificacionSeleccionada != "Todas";

            MostrarEstadoBusqueda = hayFiltros;

            EstadoBusqueda = Negocios.Count == 1
                ? "1 negocio encontrado"
                : $"{Negocios.Count} negocios encontrados";

            AvisoFiltros = "";

            if (minimo > 0 &&
                resultados.Count > 0 &&
                resultados.All(n =>
                    n.TotalResenas.GetValueOrDefault() == 0))
            {
                AvisoFiltros =
                    "Los negocios todavía no tienen reseñas.";
            }
        }
        catch (Exception ex)
        {
            if (consultaActual != _numeroConsulta)
                return;

            System.Diagnostics.Debug.WriteLine(
                "Error de búsqueda: " + ex);

            EstablecerVacio(
                "No pudimos cargar los negocios",
                "Comprueba tu conexión a internet.");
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
        MostrarEstadoBusqueda = false;

        TituloVacio = titulo;
        DescripcionVacio = descripcion;
    }

    // FAVORITOS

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
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "Error de favoritos: " + ex);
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
                "Favoritos",
                ex.Message);
        }
    }

    // NAVEGACIÓN

    [RelayCommand]
    private async Task VerServiciosAsync(int negocioId)
    {
        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(SalonDetailPage)}?negocioId={negocioId}");
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Servicios",
                ex.Message);
        }
    }

    [RelayCommand]
    private async Task AbrirMisCitasAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(MyAppointmentsPage));
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync(
                "Mis citas",
                ex.Message);
        }
    }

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
