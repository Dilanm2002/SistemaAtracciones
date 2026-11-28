using CommunityToolkit.Mvvm.ComponentModel;

namespace SocioMobileApp.Models;

/// <summary>Una salida del día (`slots[]` de `GET …/{id}/availability?date=`).</summary>
public partial class TurnoModel : ObservableObject
{
    public required string Hora { get; init; }
    public int Capacidad { get; init; }
    public int Disponibles { get; init; }

    public bool Disponible => Disponibles > 0;

    public string Texto => Disponible ? $"{Hora} · {Disponibles} {(Disponibles == 1 ? "cupo" : "cupos")}" : $"{Hora} · Agotado";

    [ObservableProperty] private bool seleccionado;
}
