using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GlamGo.Mobile.Models;
using GlamGo.Mobile.Services;
using Microsoft.Maui.Controls;

namespace GlamGo.Mobile;

public partial class HomePage : ContentPage
{
    // ========================================
    // SERVICIOS Y DATOS
    // ========================================

    private readonly ApiService _api = new();
    private readonly FavoritosService _favoritos = new();

    private readonly ObservableCollection<NegocioTarjeta>
        _negocios = new();

    private List<Categoria> _categorias = new();
    private HashSet<int> _idsFavoritos = new();

    private string _categoriaSeleccionada = "";

    private CancellationTokenSource? _busquedaCancelacion;
    private int _numeroConsulta;

    private bool _inicializado;
    private bool _cambiandoBusqueda;
    private bool _cambiandoFavorito;

    public ObservableCollection<NegocioTarjeta> Negocios
        => _negocios;

    // ========================================
    // CONSTRUCTOR
    // ========================================

    public HomePage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    // ========================================
    // INICIO
    // ========================================

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_inicializado)
        {
            await CargarFavoritosAsync();
            return;
        }

        _inicializado = true;

        await CargarFavoritosAsync();
        await CargarInicioAsync();
    }

    private async Task CargarInicioAsync()
    {
        try
        {
            _categorias = await _api.ObtenerCategoriasAsync();
        }
        catch (Exception)
        {
            _categorias = new List<Categoria>();
        }

        await ActualizarNegociosAsync();
    }

    // ========================================
    // CARGAR NEGOCIOS
    // ========================================

    private async Task ActualizarNegociosAsync()
    {
        int consultaActual = ++_numeroConsulta;

        string texto = SearchEntry.Text?.Trim() ?? "";
        string categoria = _categoriaSeleccionada;

        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        BusinessList.IsVisible = false;
        EmptySalonsCard.IsVisible = false;

        try
        {
            List<Negocio> resultados;

            // CARGAR TODOS LOS NEGOCIOS
            if (string.IsNullOrWhiteSpace(texto) &&
                string.IsNullOrWhiteSpace(categoria))
            {
                resultados = await _api.ObtenerNegociosAsync();
            }
            else
            {
                int? categoriaId = null;

                // FILTRO POR CATEGORÍA
                if (!string.IsNullOrWhiteSpace(categoria))
                {
                    var encontrada = _categorias.FirstOrDefault(
                        c => Normalizar(c.Nombre) ==
                             Normalizar(categoria));

                    if (encontrada == null)
                    {
                        if (consultaActual != _numeroConsulta)
                            return;

                        MostrarVacio(
                            "Categoría no disponible",
                            $"No encontramos la categoría {categoria}.");

                        return;
                    }

                    categoriaId = encontrada.Id;
                }

                // BUSCAR EN LA API
                resultados = await _api.BuscarNegociosAsync(
                    texto,
                    categoriaId);
            }

            if (consultaActual != _numeroConsulta)
                return;

            _negocios.Clear();

            // CREAR TARJETAS
            foreach (var negocio in resultados)
            {
                var tarjeta = new NegocioTarjeta(negocio)
                {
                    EsFavorito = _idsFavoritos.Contains(negocio.Id)
                };

                _negocios.Add(tarjeta);
            }

            BusinessList.IsVisible = _negocios.Count > 0;
            EmptySalonsCard.IsVisible = _negocios.Count == 0;

            if (_negocios.Count == 0)
            {
                MostrarVacio(
                    "No encontramos negocios",
                    "Prueba otra búsqueda o categoría. " +
                    "También puede que aún no haya negocios registrados.");
            }

            bool hayFiltro =
                !string.IsNullOrWhiteSpace(texto) ||
                !string.IsNullOrWhiteSpace(categoria);

            SearchStatusLabel.IsVisible = hayFiltro;

            SearchStatusLabel.Text = _negocios.Count == 1
                ? "1 negocio encontrado"
                : $"{_negocios.Count} negocios encontrados";
        }
        catch (Exception ex) when (
            ex is HttpRequestException or
            TaskCanceledException or
            System.Text.Json.JsonException or
            InvalidOperationException)
        {
            if (consultaActual != _numeroConsulta)
                return;

            MostrarVacio(
                "No pudimos cargar los negocios",
                "Revisa tu conexión a internet e inténtalo de nuevo.");
        }
        catch (Exception)
        {
            if (consultaActual != _numeroConsulta)
                return;

            MostrarVacio(
                "Ocurrió un problema",
                "No se pudo consultar el catálogo.");
        }
        finally
        {
            if (consultaActual == _numeroConsulta)
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
            }
        }
    }

    // ========================================
    // ESTADO VACÍO
    // ========================================

    private void MostrarVacio(
        string titulo,
        string descripcion)
    {
        _negocios.Clear();

        BusinessList.IsVisible = false;
        EmptySalonsCard.IsVisible = true;

        EmptyTitleLabel.Text = titulo;
        EmptyDescriptionLabel.Text = descripcion;

        SearchStatusLabel.IsVisible = false;
    }

    // ========================================
    // BUSCADOR
    // ========================================

    private async void OnSearchTextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        if (_cambiandoBusqueda)
            return;

        _busquedaCancelacion?.Cancel();
        _busquedaCancelacion?.Dispose();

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
            // El usuario escribió una nueva búsqueda.
        }
    }

    // ========================================
    // CATEGORÍAS
    // ========================================

    private async void OnCategoryTapped(
        object? sender,
        TappedEventArgs e)
    {
        string categoria = e.Parameter?.ToString() ?? "";

        if (string.IsNullOrWhiteSpace(categoria))
            return;

        // Si toca la misma categoría, se quita el filtro.
        _categoriaSeleccionada =
            Normalizar(_categoriaSeleccionada) ==
            Normalizar(categoria)
                ? ""
                : categoria;

        _cambiandoBusqueda = true;
        SearchEntry.Text = "";
        _cambiandoBusqueda = false;

        _busquedaCancelacion?.Cancel();

        await ActualizarNegociosAsync();
    }

    private async void OnExploreTapped(
        object? sender,
        TappedEventArgs e)
    {
        _categoriaSeleccionada = "";

        _cambiandoBusqueda = true;
        SearchEntry.Text = "";
        _cambiandoBusqueda = false;

        _busquedaCancelacion?.Cancel();

        await ActualizarNegociosAsync();

        SearchEntry.Focus();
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

    // ========================================
    // CARGAR FAVORITOS DESDE LA API
    // ========================================

    private async Task CargarFavoritosAsync()
    {
        try
        {
            var favoritos = await _favoritos.ObtenerAsync();

            _idsFavoritos = favoritos
                .Select(f => f.NegocioId)
                .ToHashSet();

            foreach (var negocio in _negocios)
            {
                negocio.EsFavorito =
                    _idsFavoritos.Contains(negocio.Id);
            }
        }
        catch (Exception)
        {
            // No bloqueamos el catálogo si falla favoritos.
        }
    }

    // ========================================
    // CORAZÓN VECTORIAL DE CADA NEGOCIO
    // ========================================

    private async void OnFavoriteHeartTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (_cambiandoFavorito ||
            !int.TryParse(
                e.Parameter?.ToString(),
                out int negocioId))
        {
            return;
        }

        var negocio = _negocios.FirstOrDefault(
            n => n.Id == negocioId);

        if (negocio == null)
            return;

        _cambiandoFavorito = true;

        try
        {
            if (negocio.EsFavorito)
            {
                // QUITAR FAVORITO
                await _favoritos.QuitarAsync(negocioId);

                _idsFavoritos.Remove(negocioId);

                negocio.EsFavorito = false;
            }
            else
            {
                // AGREGAR FAVORITO
                await _favoritos.AgregarAsync(negocioId);

                _idsFavoritos.Add(negocioId);

                negocio.EsFavorito = true;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Favoritos",
                ex.Message,
                "Aceptar");

            await CargarFavoritosAsync();
        }
        finally
        {
            _cambiandoFavorito = false;
        }
    }

    // ========================================
    // ABRIR MIS FAVORITOS DESDE EL BOTÓN
    // ========================================

    private async void OnFavoritesPageClicked(
        object? sender,
        EventArgs e)
    {
        await AbrirFavoritosAsync();
    }

    // ========================================
    // ABRIR MIS FAVORITOS DESDE EL CORAZÓN
    // VECTORIAL DEL ENCABEZADO
    // ========================================

    private async void OnFavoritesHeaderTapped(
        object? sender,
        TappedEventArgs e)
    {
        await AbrirFavoritosAsync();
    }

    // ========================================
    // NAVEGACIÓN COMPARTIDA A FAVORITOS
    // ========================================

    private async Task AbrirFavoritosAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(FavoritesPage));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Mis favoritos",
                ex.Message,
                "Aceptar");
        }
    }

    // ========================================
    // VER SERVICIOS
    // ========================================

    private async void OnViewServicesClicked(
        object? sender,
        EventArgs e)
    {
        if (sender is not Button boton ||
            !int.TryParse(
                boton.CommandParameter?.ToString(),
                out int negocioId))
        {
            return;
        }

        try
        {
            await Shell.Current.GoToAsync(
                $"{nameof(SalonDetailPage)}?negocioId={negocioId}");
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                "Servicios",
                "No fue posible abrir los detalles del salón.",
                "Aceptar");
        }
    }

    // ========================================
    // MIS CITAS
    // ========================================

    private async void OnMyAppointmentsTapped(
        object? sender,
        TappedEventArgs e)
    {
        await AbrirMisCitasAsync();
    }

    private async void OnMyAppointmentsClicked(
        object? sender,
        EventArgs e)
    {
        await AbrirMisCitasAsync();
    }

    private async Task AbrirMisCitasAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(MyAppointmentsPage));
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                "Mis citas",
                "No fue posible abrir la pantalla de citas.",
                "Aceptar");
        }
    }


    // ========================================
    // MI CUENTA / CONFIGURACIÓN
    // ========================================

    // Ícono de perfil de la barra inferior
    private async void OnProfileTapped(
        object? sender,
        TappedEventArgs e)
    {
        await AbrirMiCuentaAsync();
    }

    // Ícono de perfil junto a notificaciones
    private async void OnProfileClicked(
        object? sender,
        EventArgs e)
    {
        await AbrirMiCuentaAsync();
    }

    // Navegación al nuevo menú de cuenta
    private async Task AbrirMiCuentaAsync()
    {
        try
        {
            await Shell.Current.GoToAsync(
                nameof(AccountPage));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Mi cuenta",
                ex.Message,
                "Aceptar");
        }
    }


    // ========================================
    // NOTIFICACIONES
    // ========================================

    private async void OnNotificationsClicked(
        object? sender,
        EventArgs e)
    {
        await MostrarNotificacionesAsync();
    }

    private async void OnNotificationsTapped(
        object? sender,
        TappedEventArgs e)
    {
        await MostrarNotificacionesAsync();
    }

    private async Task MostrarNotificacionesAsync()
    {
        await DisplayAlertAsync(
            "Notificaciones",
            "Próximamente podrás consultar " +
            "las novedades de tus reservaciones.",
            "Aceptar");
    }
}

// ============================================
// MODELO VISUAL DE NEGOCIOS
// ============================================

public class NegocioTarjeta : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _esFavorito;

    // ========================================
    // ESTADO DEL FAVORITO
    // ========================================

    public bool EsFavorito
    {
        get => _esFavorito;

        set
        {
            if (_esFavorito == value)
                return;

            _esFavorito = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    nameof(EsFavorito)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    nameof(TextoFavorito)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    nameof(ColorCorazon)));
        }
    }

    // ========================================
    // COLOR DEL CORAZÓN VECTORIAL
    // ========================================

    public Color ColorCorazon =>
        EsFavorito
            ? Color.FromArgb("#D85C89")
            : Colors.Transparent;

    // SE CONSERVA POR COMPATIBILIDAD
    public string TextoFavorito =>
        EsFavorito
            ? "Quitar de favoritos"
            : "Agregar a favoritos";

    // ========================================
    // DATOS DEL NEGOCIO
    // ========================================

    public int Id { get; }

    public string Nombre { get; }

    public string? PortadaUrl { get; }

    public string DescripcionVisible { get; }

    public string UbicacionVisible { get; }

    public bool TienePortada =>
        !string.IsNullOrWhiteSpace(PortadaUrl);

    public bool SinPortada => !TienePortada;

    // ========================================
    // CONSTRUCTOR
    // ========================================

    public NegocioTarjeta(Negocio negocio)
    {
        Id = negocio.Id;

        Nombre = negocio.Nombre;

        PortadaUrl = negocio.PortadaUrl;

        DescripcionVisible =
            negocio.DescripcionVisible;

        UbicacionVisible =
            negocio.UbicacionVisible;
    }
}
