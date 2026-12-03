using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using GlamGo.Mobile.Models;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.Services;

public sealed class MyReviewsService
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(120)
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<MyReview>> ObtenerMisResenasAsync()
    {
        string? token = await SecureStorage.Default
            .GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Debes iniciar sesión para consultar tus reseñas.");
        }

        using var solicitud = new HttpRequestMessage(
            HttpMethod.Get,
            "api/reviews/my");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        using var respuesta = await Http.SendAsync(solicitud);

        string contenido = await respuesta.Content
            .ReadAsStringAsync();

        JsonDocument documento;

        try
        {
            documento = JsonDocument.Parse(contenido);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                $"El servidor devolvió una respuesta inválida. " +
                $"Código HTTP: {(int)respuesta.StatusCode}");
        }

        using (documento)
        {
            JsonElement raiz = documento.RootElement;

            bool exito = respuesta.IsSuccessStatusCode;

            if (raiz.TryGetProperty("success", out var success) &&
                success.ValueKind == JsonValueKind.False)
            {
                exito = false;
            }

            if (!exito)
            {
                string mensaje = "No se pudieron consultar las reseñas.";

                if (raiz.TryGetProperty("message", out var message) &&
                    message.ValueKind == JsonValueKind.String)
                {
                    mensaje = message.GetString() ?? mensaje;
                }

                throw new InvalidOperationException(mensaje);
            }

            if (!raiz.TryGetProperty("data", out var data) ||
                data.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    "La API no devolvió una lista válida de reseñas.");
            }

            var resenas = JsonSerializer.Deserialize<List<MyReview>>(
                data.GetRawText(),
                JsonOptions);

            return resenas ?? new List<MyReview>();
        }
    }
}
