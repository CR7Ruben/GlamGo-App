using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.Services;

public sealed class FavoritoDto
{
    [JsonPropertyName("negocio_id")]
    public int NegocioId { get; set; }

    [JsonPropertyName("negocio_nombre")]
    public string Nombre { get; set; } = "";
}

public sealed class FavoritosService
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static async Task<HttpRequestMessage> SolicitudAsync(
        HttpMethod metodo,
        string ruta)
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException(
                "Inicia sesión como cliente para usar favoritos.");

        var solicitud = new HttpRequestMessage(metodo, ruta);

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return solicitud;
    }

    private static async Task<JsonDocument> EnviarAsync(
        HttpRequestMessage solicitud)
    {
        using var respuesta = await Http.SendAsync(solicitud);

        string texto = await respuesta.Content.ReadAsStringAsync();

        JsonDocument documento;

        try
        {
            documento = JsonDocument.Parse(texto);
        }
        catch (JsonException)
        {
            throw new Exception(
                $"Respuesta inválida del servidor (HTTP {(int)respuesta.StatusCode}).");
        }

        var raiz = documento.RootElement;

        bool exito = respuesta.IsSuccessStatusCode &&
            !(raiz.TryGetProperty("success", out var success) &&
              success.ValueKind == JsonValueKind.False);

        if (!exito)
        {
            string mensaje =
                raiz.TryGetProperty("message", out var m) &&
                m.ValueKind == JsonValueKind.String
                    ? m.GetString() ?? "Error en favoritos"
                    : $"Error HTTP {(int)respuesta.StatusCode}";

            documento.Dispose();
            throw new Exception(mensaje);
        }

        return documento;
    }

    public async Task<List<FavoritoDto>> ObtenerAsync()
    {
        using var solicitud = await SolicitudAsync(
            HttpMethod.Get,
            "api/favorites/my");

        using var documento = await EnviarAsync(solicitud);

        if (!documento.RootElement.TryGetProperty(
                "data", out var datos) ||
            datos.ValueKind != JsonValueKind.Array)
        {
            throw new Exception(
                "La API no devolvió una lista de favoritos válida.");
        }

        return JsonSerializer.Deserialize<List<FavoritoDto>>(
            datos.GetRawText(), JsonOptions) ?? new();
    }

    public async Task AgregarAsync(int negocioId)
    {
        using var solicitud = await SolicitudAsync(
            HttpMethod.Post,
            "api/favorites");

        solicitud.Content = JsonContent.Create(
            new { negocio_id = negocioId });

        using var documento = await EnviarAsync(solicitud);
    }

    public async Task QuitarAsync(int negocioId)
    {
        using var solicitud = await SolicitudAsync(
            HttpMethod.Delete,
            $"api/favorites/{negocioId}");

        using var documento = await EnviarAsync(solicitud);
    }
}
