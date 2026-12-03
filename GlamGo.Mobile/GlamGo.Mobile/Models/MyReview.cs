using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GlamGo.Mobile.Models;

public class MyReview
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("cita_id")]
    public int CitaId { get; set; }

    [JsonPropertyName("negocio_id")]
    public int NegocioId { get; set; }

    [JsonPropertyName("negocio_nombre")]
    public string? NegocioNombre { get; set; }

    [JsonPropertyName("calificacion")]
    public int Calificacion { get; set; }

    [JsonPropertyName("comentario")]
    public string? Comentario { get; set; }

    [JsonPropertyName("respuesta")]
    public string? Respuesta { get; set; }

    [JsonPropertyName("respondido_en")]
    public DateTimeOffset? RespondidoEn { get; set; }

    [JsonPropertyName("creado_en")]
    public DateTimeOffset CreadoEn { get; set; }

    [JsonPropertyName("oculta")]
    public bool Oculta { get; set; }

    [JsonPropertyName("fotos")]
    public List<MyReviewPhoto> Fotos { get; set; } = new();

    [JsonIgnore]
    public string NombreNegocio =>
        string.IsNullOrWhiteSpace(NegocioNombre)
            ? "Negocio de GlamGo"
            : NegocioNombre;

    [JsonIgnore]
    public string Estrellas =>
        new string('★', Math.Clamp(Calificacion, 0, 5)) +
        new string('☆', 5 - Math.Clamp(Calificacion, 0, 5));

    [JsonIgnore]
    public string FechaTexto =>
        CreadoEn == default
            ? "Fecha no disponible"
            : CreadoEn.ToLocalTime().ToString("dd/MM/yyyy");

    [JsonIgnore]
    public bool TieneComentario =>
        !string.IsNullOrWhiteSpace(Comentario);

    [JsonIgnore]
    public bool TieneRespuesta =>
        !string.IsNullOrWhiteSpace(Respuesta);

    [JsonIgnore]
    public bool TieneFotos =>
        Fotos != null && Fotos.Count > 0;

    [JsonIgnore]
    public string EstadoVisibilidad =>
        Oculta ? "Reseña oculta" : "Reseña visible";
}

public class MyReviewPhoto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("imagen_url")]
    public string? ImagenUrl { get; set; }

    [JsonPropertyName("creado_en")]
    public DateTimeOffset CreadoEn { get; set; }
}
