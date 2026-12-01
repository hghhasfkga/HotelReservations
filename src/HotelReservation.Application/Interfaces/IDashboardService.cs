using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonthlyRevenueDto>> GetMonthlyRevenueAsync(int year, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OccupancyDto>> GetOccupancyAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
