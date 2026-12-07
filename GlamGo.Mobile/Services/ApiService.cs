using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using GlamGo.Mobile.Models;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.Services;

public class ApiService
{
    private readonly HttpClient _httpClient;

    public ApiService()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(
                "https://glamgo-api-spcd.onrender.com/"),

            Timeout = TimeSpan.FromSeconds(60)
        };
    }

    // ==========================================
    // INICIAR SESIÓN
    // ==========================================

    public async Task<(bool Exito, string Mensaje)> IniciarSesionAsync(
        string correo,
        string contrasena)
    {
        try
        {
            var datos = new
            {
                email = correo,
                password = contrasena
            };

            using var respuesta = await _httpClient.PostAsJsonAsync(
                "api/auth/login",
                datos);

            using var contenido = await respuesta.Content
                .ReadFromJsonAsync<JsonDocument>();

            if (contenido == null)
            {
                return (
                    false,
                    "El servidor no devolvió una respuesta válida."
                );
            }

            var raiz = contenido.RootElement;

            string mensaje = raiz.TryGetProperty(
                "message", out var mensajeJson)
                ? mensajeJson.GetString() ?? "Error desconocido."
                : "Error desconocido.";

            if (!respuesta.IsSuccessStatusCode)
            {
                return (false, mensaje);
            }

            if (!raiz.TryGetProperty("data", out var data) ||
                !data.TryGetProperty("token", out var tokenJson))
            {
                return (
                    false,
                    "No se recibió el token de sesión."
                );
            }

            string token = tokenJson.GetString() ?? "";

            if (string.IsNullOrWhiteSpace(token))
            {
                return (
                    false,
                    "No se recibió el token de sesión."
                );
            }

            await SecureStorage.Default.SetAsync(
                "auth_token",
                token);

            return (true, mensaje);
        }
        catch (HttpRequestException)
        {
            return (
                false,
                "No se pudo conectar con la API de GlamGo."
            );
        }
        catch (TaskCanceledException)
        {
            return (
                false,
                "El servidor tardó demasiado en responder."
            );
        }
        catch (JsonException)
        {
            return (
                false,
                "El servidor devolvió información no válida."
            );
        }
        catch (Exception)
        {
            return (
                false,
                "Ocurrió un error al iniciar sesión."
            );
        }
    }

    // ==========================================
    // REGISTRAR USUARIO
    // ==========================================

    public async Task<(bool Exito, string Mensaje)> RegistrarUsuarioAsync(
        string nombre,
        string correo,
        string telefono,
        string contrasena)
    {
        try
        {
            var datos = new
            {
                nombre = nombre,
                email = correo,
                telefono = telefono,
                password = contrasena,
                rol = "cliente"
            };

            using var respuesta = await _httpClient.PostAsJsonAsync(
                "api/auth/register",
                datos);

            using var contenido = await respuesta.Content
                .ReadFromJsonAsync<JsonDocument>();

            if (contenido == null)
            {
                return (
                    false,
                    "El servidor no devolvió una respuesta válida."
                );
            }

            var raiz = contenido.RootElement;

            string mensaje = raiz.TryGetProperty(
                "message", out var mensajeJson)
                ? mensajeJson.GetString() ?? "No se recibió un mensaje."
                : "No se recibió un mensaje.";

            return (
                respuesta.IsSuccessStatusCode,
                mensaje
            );
        }
        catch (HttpRequestException)
        {
            return (
                false,
                "No se pudo conectar con el servidor de GlamGo."
            );
        }
        catch (TaskCanceledException)
        {
            return (
                false,
                "El servidor tardó demasiado en responder."
            );
        }
        catch (JsonException)
        {
            return (
                false,
                "El servidor devolvió información no válida."
            );
        }
        catch (Exception)
        {
            return (
                false,
                "Ocurrió un error al intentar registrar la cuenta."
            );
        }
    }

    // ==========================================
    // OBTENER NEGOCIOS ACTIVOS
    // GET /api/businesses
    // ==========================================

    public async Task<List<Negocio>> ObtenerNegociosAsync()
    {
        using var respuesta = await _httpClient.GetAsync(
            "api/businesses");

        respuesta.EnsureSuccessStatusCode();

        using var documento = await respuesta.Content
            .ReadFromJsonAsync<JsonDocument>();

        if (documento == null)
        {
            throw new Exception(
                "La API devolvió una respuesta vacía."
            );
        }

        var raiz = documento.RootElement;

        if (!RespuestaExitosa(raiz))
        {
            throw new Exception(
                ObtenerMensaje(raiz,
                    "No se pudieron obtener los negocios.")
            );
        }

        if (!raiz.TryGetProperty("data", out var data))
        {
            throw new Exception(
                "La respuesta no contiene datos de negocios."
            );
        }

        // Admite una lista directa o una lista
        // dentro de la propiedad "negocios".
        JsonElement lista = data;

        if (data.ValueKind == JsonValueKind.Object &&
            data.TryGetProperty("negocios", out var negocios))
        {
            lista = negocios;
        }

        if (lista.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException(
                "El formato de la lista de negocios no es válido."
            );
        }

        return lista.Deserialize<List<Negocio>>()
            ?? new List<Negocio>();
    }

    // ==========================================
    // OBTENER CATEGORÍAS
    // GET /api/categories
    // ==========================================

    public async Task<List<Categoria>> ObtenerCategoriasAsync()
    {
        using var respuesta = await _httpClient.GetAsync(
            "api/categories");

        respuesta.EnsureSuccessStatusCode();

        using var documento = await respuesta.Content
            .ReadFromJsonAsync<JsonDocument>();

        if (documento == null)
        {
            throw new Exception(
                "La API devolvió una respuesta vacía."
            );
        }

        var raiz = documento.RootElement;

        if (!RespuestaExitosa(raiz))
        {
            throw new Exception(
                ObtenerMensaje(raiz,
                    "No se pudieron obtener las categorías.")
            );
        }

        if (!raiz.TryGetProperty("data", out var data))
        {
            throw new Exception(
                "La respuesta no contiene categorías."
            );
        }

        // Admite una lista directa o una lista
        // dentro de la propiedad "categorias".
        JsonElement lista = data;

        if (data.ValueKind == JsonValueKind.Object &&
            data.TryGetProperty("categorias", out var categorias))
        {
            lista = categorias;
        }

        if (lista.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException(
                "El formato de las categorías no es válido."
            );
        }

        return lista.Deserialize<List<Categoria>>()
            ?? new List<Categoria>();
    }

    // ==========================================
    // BUSCAR NEGOCIOS
    // GET /api/businesses/search
    // ==========================================

    
        public async Task<List<Negocio>> BuscarNegociosAsync(
            string busqueda = "",
            int? categoriaId = null)
        {
            return await BuscarNegociosFiltradosAsync(
                busqueda,
                categoriaId,
                "nombre");
        }

        public async Task<List<Negocio>> BuscarNegociosFiltradosAsync(
            string busqueda = "",
            int? categoriaId = null,
            string orden = "nombre")
        {
            var todos = new List<Negocio>();
            const int limite = 50;
            int pagina = 1;
            int totalPaginas;

            do
            {
                var parametros = new List<string>
                {
                    $"page={pagina}",
                    $"limit={limite}",
                    "orden=" + (orden == "calificacion"
                        ? "calificacion"
                        : "nombre")
                };

                if (!string.IsNullOrWhiteSpace(busqueda))
                {
                    parametros.Add(
                        "search=" +
                        Uri.EscapeDataString(busqueda.Trim()));
                }

                if (categoriaId.HasValue)
                {
                    parametros.Add(
                        $"categoria_id={categoriaId.Value}");
                }

                string ruta = "api/businesses/search?" +
                            string.Join("&", parametros);

                using var respuesta =
                    await _httpClient.GetAsync(ruta);

                respuesta.EnsureSuccessStatusCode();

                using var documento = await respuesta.Content
                    .ReadFromJsonAsync<JsonDocument>();

                        if (documento == null)
                    throw new JsonException(
                        "La API devolvió una respuesta vacía.");

                var raiz = documento.RootElement;

                if (!RespuestaExitosa(raiz))
                {
                    throw new Exception(
                        ObtenerMensaje(
                            raiz,
                            "No se pudo realizar la búsqueda."));
                }

                if (!raiz.TryGetProperty("data", out var data) ||
                    !data.TryGetProperty("negocios", out var lista) ||
                    lista.ValueKind != JsonValueKind.Array)
                {
                    throw new JsonException(
                        "La API no devolvió una lista válida.");
                }

                var negocios =
                    lista.Deserialize<List<Negocio>>()
                    ?? new List<Negocio>();

                todos.AddRange(negocios);

                totalPaginas = 1;

                if (data.TryGetProperty(
                        "total_pages",
                        out var totalJson) &&
                    totalJson.TryGetInt32(out int total))
                {
                    totalPaginas = total;
                }

                pagina++;

            } while (pagina <= totalPaginas);

            return todos;
        }


    // ==========================================
    // MÉTODOS AUXILIARES
    // ==========================================

    private static bool RespuestaExitosa(JsonElement raiz)
    {
        return raiz.TryGetProperty(
                   "success", out var success)
               && success.ValueKind == JsonValueKind.True;
    }

    private static string ObtenerMensaje(
        JsonElement raiz,
        string mensajePredeterminado)
    {
        if (raiz.TryGetProperty("message", out var mensaje) &&
            mensaje.ValueKind == JsonValueKind.String)
        {
            return mensaje.GetString()
                ?? mensajePredeterminado;
        }

        return mensajePredeterminado;
    }
}
