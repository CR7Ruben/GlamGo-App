namespace GlamGo.Mobile.Models;

public class FavoritoItem
{
    public int NegocioId { get; set; }

    public string Nombre { get; set; } = "";

    public string NombreMostrar =>
        string.IsNullOrWhiteSpace(Nombre)
            ? "Negocio de GlamGo"
            : Nombre;
}
