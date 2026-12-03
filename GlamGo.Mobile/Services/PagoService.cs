using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace GlamGo.Mobile.Services;

public static class PagoService
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri("https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(60)
    };

    // Crea la sesión de Stripe Checkout y regresa la URL donde el cliente paga
    public static async Task<string> ObtenerUrlCheckoutAsync(int citaId, string token)
    {
        using var solicitud = new HttpRequestMessage(
            HttpMethod.Post, $"api/appointments/{citaId}/checkout");
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await Http.SendAsync(solicitud);
        using var documento = await LeerAsync(respuesta);

        string? url = LeerTexto(LeerData(documento.RootElement), "checkout_url");
        if (string.IsNullOrWhiteSpace(url))
            throw new Exception("No se recibió la página de pago.");

        return url;
    }

    // Pregunta al servidor si Stripe ya confirmó el pago. Regresa "pagado", "pendiente", etc.
    public static async Task<string?> VerificarPagoAsync(int citaId, string token)
    {
        using var solicitud = new HttpRequestMessage(
            HttpMethod.Post, $"api/appointments/{citaId}/sync-payment");
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await Http.SendAsync(solicitud);
        using var documento = await LeerAsync(respuesta);

        return LeerTexto(LeerData(documento.RootElement), "estado_pago");
    }

    private static async Task<JsonDocument> LeerAsync(HttpResponseMessage respuesta)
    {
        string contenido = await respuesta.Content.ReadAsStringAsync();

        JsonDocument documento;
        try
        {
            documento = JsonDocument.Parse(contenido);
        }
        catch (JsonException)
        {
            throw new Exception("El servidor devolvió una respuesta inválida.");
        }

        bool exito = respuesta.IsSuccessStatusCode;
        if (documento.RootElement.TryGetProperty("success", out var s) &&
            s.ValueKind == JsonValueKind.False)
            exito = false;

        if (!exito)
        {
            string mensaje =
                documento.RootElement.TryGetProperty("message", out var m) &&
                m.ValueKind == JsonValueKind.String
                    ? m.GetString() ?? "Error en el servidor"
                    : $"Error HTTP {(int)respuesta.StatusCode}";

            documento.Dispose();
            throw new Exception(mensaje);
        }

        return documento;
    }

    private static JsonElement LeerData(JsonElement raiz) =>
        raiz.TryGetProperty("data", out var data) ? data : default;

    private static string? LeerTexto(JsonElement elemento, string nombre) =>
        elemento.ValueKind == JsonValueKind.Object &&
        elemento.TryGetProperty(nombre, out var v) &&
        v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
}