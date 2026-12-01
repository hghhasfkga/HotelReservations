using HotelReservation.Application.Dtos;

namespace HotelReservation.Web.Models;

public sealed class RoomSearchViewModel
{
    public DateTime CheckIn { get; set; } = DateTime.Today.AddDays(1);

    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(2);

    public int Guests { get; set; } = 1;

    public IReadOnlyList<AvailableRoomDto> Results { get; set; } = Array.Empty<AvailableRoomDto>();
}

public sealed class CreateReservationViewModel
{
    public int RoomId { get; set; }

    public DateTime CheckIn { get; set; } = DateTime.Today.AddDays(1);

    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(2);

    public int Guests { get; set; } = 1;

    public string? Notes { get; set; }

    public IReadOnlyList<AvailableRoomDto> Rooms { get; set; } = Array.Empty<AvailableRoomDto>();

    public string? Error { get; set; }
}
