using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using GlamGo.Mobile.Models;

namespace GlamGo.Mobile.Services;

public sealed class BusquedaNegociosService
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<Negocio>> BuscarAsync(
        string texto = "",
        int? categoriaId = null,
        string orden = "nombre")
    {
        var resultados = new List<Negocio>();

        const int limite = 50;
        int pagina = 1;
        int totalPaginas;

        do
        {
            var parametros = new List<string>
            {
                $"page={pagina}",
                $"limit={limite}",
                "orden=" + (
                    orden == "calificacion"
                        ? "calificacion"
                        : "nombre")
            };

            if (!string.IsNullOrWhiteSpace(texto))
            {
                parametros.Add(
                    "search=" +
                    Uri.EscapeDataString(texto.Trim()));
            }

            if (categoriaId.HasValue)
            {
                parametros.Add(
                    $"categoria_id={categoriaId.Value}");
            }

            string ruta = "api/businesses/search?" +
                          string.Join("&", parametros);

            using var respuesta = await Http.GetAsync(ruta);

            respuesta.EnsureSuccessStatusCode();

            using var documento =
                await respuesta.Content
                    .ReadFromJsonAsync<JsonDocument>();

            if (documento == null)
                throw new JsonException(
                    "El servidor devolvió una respuesta vacía.");

            var raiz = documento.RootElement;

            if (!raiz.TryGetProperty("success", out var exito) ||
                exito.ValueKind != JsonValueKind.True)
            {
                string mensaje = "No se pudo buscar negocios.";

                if (raiz.TryGetProperty(
                    "message", out var mensajeJson))
                {
                    mensaje = mensajeJson.GetString() ?? mensaje;
                }

                throw new Exception(mensaje);
            }

            if (!raiz.TryGetProperty("data", out var data) ||
                data.ValueKind != JsonValueKind.Object ||
                !data.TryGetProperty("negocios", out var lista) ||
                lista.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException(
                    "La respuesta no contiene negocios válidos.");
            }

            var negocios = JsonSerializer.Deserialize<List<Negocio>>(
                lista.GetRawText(),
                Opciones) ?? new List<Negocio>();

            resultados.AddRange(negocios);

            totalPaginas = 1;

            if (data.TryGetProperty(
                    "total_pages", out var paginasJson) &&
                paginasJson.TryGetInt32(out int total))
            {
                totalPaginas = total;
            }

            pagina++;

        } while (pagina <= totalPaginas);

        return resultados;
    }
}
