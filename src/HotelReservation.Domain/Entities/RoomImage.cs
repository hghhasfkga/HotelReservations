using HotelReservation.Domain.Common;

namespace HotelReservation.Domain.Entities;

public class RoomImage : Entity
{
    public int RoomTypeId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? Caption { get; set; }
    public bool IsPrimary { get; set; }

    public RoomType RoomType { get; set; } = null!;
}
