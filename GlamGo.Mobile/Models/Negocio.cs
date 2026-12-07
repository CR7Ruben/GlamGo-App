using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GlamGo.Mobile.Models;

public class Negocio
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = "";

    [JsonPropertyName("eslogan")]
    public string? Eslogan { get; set; }

    [JsonPropertyName("descripcion")]
    public string? Descripcion { get; set; }

    [JsonPropertyName("telefono")]
    public string? Telefono { get; set; }

    [JsonPropertyName("direccion")]
    public string? Direccion { get; set; }

    [JsonPropertyName("ciudad")]
    public string? Ciudad { get; set; }

    [JsonPropertyName("logo_url")]
    public string? LogoUrl { get; set; }

    [JsonPropertyName("portada_url")]
    public string? PortadaUrl { get; set; }

    [JsonPropertyName("calificacion_promedio")]
    public double? CalificacionPromedio { get; set; }

    [JsonPropertyName("total_resenas")]
    public int? TotalResenas { get; set; }

    [JsonPropertyName("categorias")]
    public List<Categoria> Categorias { get; set; } = new();

    [JsonIgnore]
    public string DescripcionVisible =>
        !string.IsNullOrWhiteSpace(Eslogan)
            ? Eslogan
            : !string.IsNullOrWhiteSpace(Descripcion)
                ? Descripcion
                : "Servicios de belleza y bienestar";

    [JsonIgnore]
    public string UbicacionVisible =>
        !string.IsNullOrWhiteSpace(Ciudad)
            ? Ciudad
            : !string.IsNullOrWhiteSpace(Direccion)
                ? Direccion
                : "Ubicación no especificada";
}
