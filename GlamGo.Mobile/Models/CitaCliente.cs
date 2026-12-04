using System;
using System.Globalization;
using Microsoft.Maui.Graphics;

namespace GlamGo.Mobile.Models;

public class CitaCliente
{
    private static readonly CultureInfo CulturaMx =
        CultureInfo.GetCultureInfo("es-MX");

    private static readonly TimeZoneInfo ZonaSonora =
        ObtenerZonaSonora();

    public int Id { get; set; }
    public string Negocio { get; set; } = "";
    public string Servicio { get; set; } = "";
    public string Estilista { get; set; } = "";
    public string Estado { get; set; } = "";
    public string EstadoPago { get; set; } = "";
    public DateTimeOffset? Inicio { get; set; }
    public decimal? Precio { get; set; }

    public string NegocioTexto => "🌸 " + Negocio;
    public string ServicioTexto => "✨ " + Servicio;
    public string EstilistaTexto => "👩‍🎨 Estilista: " + Estilista;

    public string FechaTexto
    {
        get
        {
            if (!Inicio.HasValue)
                return "📅 Fecha no disponible";

            var local = TimeZoneInfo.ConvertTime(
                Inicio.Value, ZonaSonora);

            return "📅 " + local.ToString(
                "dd 'de' MMMM 'de' yyyy · hh:mm tt",
                CulturaMx);
        }
    }

    public string EstadoTexto =>
        "Estado: " + PrimeraMayuscula(Estado);

    public string EstadoPagoTexto =>
        "Pago: " + PrimeraMayuscula(EstadoPago);

    public string PrecioTexto =>
        Precio.HasValue
            ? "Total: " + Precio.Value.ToString("C2", CulturaMx)
            : "";

    public bool MostrarPrecio => Precio.HasValue;

    public Color ColorEstado => Estado.ToLowerInvariant() switch
    {
        "confirmada" => Color.FromArgb("#2E8B57"),
        "pendiente" => Color.FromArgb("#C58A20"),
        "cancelada" => Color.FromArgb("#B94A48"),
        "completada" => Color.FromArgb("#2E8B57"),
        "expirada" => Color.FromArgb("#B94A48"),
        "no_asistio" => Color.FromArgb("#B94A48"),
        _ => Color.FromArgb("#666666")
    };

    public bool EsActiva =>
        Estado.Equals("pendiente", StringComparison.OrdinalIgnoreCase) ||
        Estado.Equals("confirmada", StringComparison.OrdinalIgnoreCase);

    public bool EsProxima =>
        Inicio.HasValue &&
        Inicio.Value > DateTimeOffset.UtcNow &&
        EsActiva;

    public bool PuedePagar =>
        EsProxima &&
        Id > 0 &&
        EstadoPago.Equals(
            "pendiente", StringComparison.OrdinalIgnoreCase);

    public bool PuedeCancelar => EsProxima && Id > 0;

    public bool PuedeCalificar =>
        !EsProxima &&
        Id > 0 &&
        Estado.Equals(
            "completada", StringComparison.OrdinalIgnoreCase);

    private static string PrimeraMayuscula(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return "Desconocido";

        return char.ToUpperInvariant(texto[0]) + texto[1..];
    }

    private static TimeZoneInfo ObtenerZonaSonora()
    {
        foreach (string id in new[]
        {
            "America/Hermosillo",
            "US Mountain Standard Time"
        })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.Local;
    }
}
