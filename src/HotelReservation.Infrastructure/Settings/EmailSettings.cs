namespace HotelReservation.Infrastructure.Settings;

public sealed class EmailSettings
{
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 25;
    public bool EnableSsl { get; set; }
    public string? User { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "noreply@hotel.demo";
    public string FromName { get; set; } = "Hotel Reservation";
}
