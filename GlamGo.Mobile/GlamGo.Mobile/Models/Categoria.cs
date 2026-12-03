using System.Text.Json.Serialization;

namespace GlamGo.Mobile.Models;

public class Categoria
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = "";

    [JsonPropertyName("icono")]
    public string? Icono { get; set; }
}
