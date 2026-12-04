using System.Globalization;

namespace GlamGo.Mobile.Models;

public class ServicioSalon
{
    public int Id { get; set; }

    public string Nombre { get; set; } = "";

    public string Descripcion { get; set; } = "";

    public decimal Precio { get; set; }

    public int DuracionMin { get; set; }

    public string PrecioTexto =>
        Precio.ToString(
            "C2",
            CultureInfo.GetCultureInfo("es-MX"));

    public string DuracionTexto =>
        $"Duración: {DuracionMin} minutos";

    public bool TieneDescripcion =>
        !string.IsNullOrWhiteSpace(Descripcion);
}
