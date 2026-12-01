using HotelReservation.Domain.Common;

namespace HotelReservation.Domain.Entities;

public class RoomType : Entity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Capacity { get; set; } = 2;
    public decimal BasePrice { get; set; }
    public decimal? SizeSqm { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<RoomImage> Images { get; set; } = new List<RoomImage>();
    public ICollection<SeasonalRate> SeasonalRates { get; set; } = new List<SeasonalRate>();
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}
