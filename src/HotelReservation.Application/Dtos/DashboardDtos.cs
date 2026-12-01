namespace HotelReservation.Application.Dtos;

public record DashboardDto(
    int TotalReservations,
    int ConfirmedReservations,
    int ActiveClients,
    int TotalRooms,
    int AvailableRooms,
    int OccupiedRooms,
    decimal TodayRevenue,
    decimal MonthRevenue,
    decimal OutstandingAmount,
    int UnreadAlerts,
    IReadOnlyList<ReservationDto> RecentReservations);

public record MonthlyRevenueDto(int Year, int Month, string MonthName, decimal Revenue, int Reservations);

public record OccupancyDto(DateTime Date, int TotalRooms, int OccupiedRooms, double OccupancyRate);
