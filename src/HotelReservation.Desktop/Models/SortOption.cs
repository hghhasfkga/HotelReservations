namespace HotelReservation.Desktop.Models;

/// <summary>
/// Option de tri affichée dans les listes (clé du service + sens).
/// </summary>
public sealed record SortOption(string Label, string Key, bool Descending = false)
{
    public override string ToString() => Label;
}
