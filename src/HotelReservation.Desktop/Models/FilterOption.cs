namespace HotelReservation.Desktop.Models;

/// <summary>
/// Option affichée dans un ComboBox de filtrage. Une valeur null représente "Tous".
/// </summary>
public sealed record FilterOption<T>(string Label, T? Value) where T : struct
{
    public override string ToString() => Label;
}
