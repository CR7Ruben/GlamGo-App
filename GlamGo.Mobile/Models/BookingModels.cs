using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Graphics;

namespace GlamGo.Mobile.Models;

public class ServicioReserva
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public decimal Precio { get; set; }
    public int DuracionMin { get; set; }

    public string PrecioTexto =>
        Precio.ToString("C2", CultureInfo.GetCultureInfo("es-MX"));

    public string NombrePrecio => $"{Nombre} - {PrecioTexto}";
}

public class EstilistaReserva
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public partial class HorarioReserva : ObservableObject
{
    public DateTimeOffset Inicio { get; set; }

    public List<EstilistaReserva> EstilistasDisponibles { get; set; } = new();

    private static readonly TimeZoneInfo ZonaSonora =
        TimeZoneInfo.FindSystemTimeZoneById("America/Hermosillo");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorFondo))]
    [NotifyPropertyChangedFor(nameof(ColorTexto))]
    private bool isSelected;

    public Color ColorFondo =>
        IsSelected ? Color.FromArgb("#D85C89") : Color.FromArgb("#FCE4EC");

    public Color ColorTexto =>
        IsSelected ? Colors.White : Color.FromArgb("#A63D69");

    public string HoraTexto
    {
        get
        {
            var horaLocal = TimeZoneInfo.ConvertTime(Inicio, ZonaSonora);

            return horaLocal.ToString(
                "h:mm tt",
                CultureInfo.GetCultureInfo("es-MX"));
        }
    }
}
