using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace GlamGo.Mobile.Services;

public class PasswordRecoveryService
{
    private readonly HttpClient _httpClient;

    public PasswordRecoveryService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<(bool Exito, string Mensaje)>
        SolicitarRecuperacionAsync(string correo)
    {
        using var respuesta =
            await _httpClient.PostAsJsonAsync(
                "api/auth/forgot-password",
                new
                {
                    email = correo
                });

        string contenido =
            await respuesta.Content.ReadAsStringAsync();

        using var documento =
            JsonDocument.Parse(contenido);

        JsonElement raiz = documento.RootElement;

        string mensaje =
            "Si el correo está registrado, recibirás " +
            "instrucciones para recuperar tu contraseña.";

        if (raiz.TryGetProperty(
                "message",
                out var propiedadMensaje) &&
            propiedadMensaje.ValueKind ==
                JsonValueKind.String)
        {
            mensaje = propiedadMensaje.GetString()
                ?? mensaje;
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return (false, mensaje);
        }

        if (raiz.TryGetProperty(
                "success",
                out var success) &&
            success.ValueKind == JsonValueKind.False)
        {
            return (false, mensaje);
        }

        return (true, mensaje);
    }
}
