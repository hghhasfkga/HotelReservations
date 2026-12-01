using HotelReservation.Domain.Common;

namespace HotelReservation.Domain.Entities;

public class SeasonalRate : Entity
{
    public int RoomTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Price { get; set; }

    public RoomType RoomType { get; set; } = null!;
}
