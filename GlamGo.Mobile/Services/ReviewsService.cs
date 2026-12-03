using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace GlamGo.Mobile.Services;

public sealed class ReviewsService
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(
            "https://glamgo-api-spcd.onrender.com/"),
        Timeout = TimeSpan.FromSeconds(120)
    };

    private static async Task<string> ObtenerTokenAsync()
    {
        string? token = await SecureStorage.Default
            .GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException(
                "Debes iniciar sesión para publicar una reseña.");

        return token;
    }

    private static async Task<JsonDocument> EnviarAsync(
        HttpRequestMessage solicitud)
    {
        using var respuesta = await Http.SendAsync(solicitud);
        string contenido = await respuesta.Content.ReadAsStringAsync();

        JsonDocument documento;

        try
        {
            documento = JsonDocument.Parse(contenido);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                $"El servidor devolvió una respuesta inválida " +
                $"(HTTP {(int)respuesta.StatusCode}).");
        }

        var raiz = documento.RootElement;

        bool exito = respuesta.IsSuccessStatusCode;

        if (raiz.TryGetProperty("success", out var valor) &&
            valor.ValueKind == JsonValueKind.False)
        {
            exito = false;
        }

        if (!exito)
        {
            string mensaje = raiz.TryGetProperty(
                "message", out var propiedad)
                && propiedad.ValueKind == JsonValueKind.String
                ? propiedad.GetString() ?? "Error desconocido."
                : $"Error HTTP {(int)respuesta.StatusCode}";

            documento.Dispose();
            throw new InvalidOperationException(mensaje);
        }

        return documento;
    }

    public async Task<int> CrearResenaAsync(
        int citaId,
        int calificacion,
        string comentario)
    {
        if (citaId <= 0)
            throw new ArgumentException("La cita no es válida.");

        if (calificacion < 1 || calificacion > 5)
            throw new ArgumentException(
                "Selecciona una calificación de 1 a 5 estrellas.");

        if (comentario.Length > 2000)
            throw new ArgumentException(
                "El comentario no puede superar 2000 caracteres.");

        string token = await ObtenerTokenAsync();

        using var solicitud = new HttpRequestMessage(
            HttpMethod.Post, "api/reviews");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        solicitud.Content = JsonContent.Create(new
        {
            cita_id = citaId,
            calificacion,
            comentario = comentario.Trim()
        });

        using var documento = await EnviarAsync(solicitud);
        var raiz = documento.RootElement;

        if (!raiz.TryGetProperty("data", out var data) ||
            !data.TryGetProperty("id", out var idJson) ||
            !idJson.TryGetInt32(out int id) ||
            id <= 0)
        {
            throw new InvalidOperationException(
                "El servidor confirmó la publicación, pero no " +
                "devolvió el ID de la reseña. No vuelvas a " +
                "publicarla sin verificar primero.");
        }

        return id;
    }

    public async Task SubirFotosAsync(
        int resenaId,
        IReadOnlyList<FileResult> fotos)
    {
        if (resenaId <= 0)
            throw new ArgumentException("La reseña no es válida.");

        if (fotos.Count == 0 || fotos.Count > 5)
            throw new ArgumentException(
                "Debes seleccionar entre 1 y 5 fotografías.");

        string token = await ObtenerTokenAsync();

        using var formulario = new MultipartFormDataContent();

        foreach (var foto in fotos)
        {
            string extension = Path.GetExtension(
                foto.FileName).ToLowerInvariant();

            string tipo = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => throw new InvalidOperationException(
                    "Solo se permiten imágenes JPG, PNG o WEBP.")
            };

            await using var origen = await foto.OpenReadAsync();
            using var memoria = new MemoryStream();

            byte[] buffer = new byte[81920];
            int leidos;

            while ((leidos = await origen.ReadAsync(
                buffer.AsMemory())) > 0)
            {
                if (memoria.Length + leidos > 5 * 1024 * 1024)
                    throw new InvalidOperationException(
                        $"La fotografía {foto.FileName} supera 5 MB.");

                await memoria.WriteAsync(
                    buffer.AsMemory(0, leidos));
            }

            var contenido = new ByteArrayContent(
                memoria.ToArray());

            contenido.Headers.ContentType =
                new MediaTypeHeaderValue(tipo);

            formulario.Add(
                contenido,
                "imagenes",
                foto.FileName);
        }

        using var solicitud = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/reviews/{resenaId}/photos");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        solicitud.Content = formulario;

        using var documento = await EnviarAsync(solicitud);
    }
}
