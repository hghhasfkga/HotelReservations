using System.Globalization;
using System.Linq.Expressions;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class DashboardService : IDashboardService
{
    private static readonly Expression<Func<Reservation, ReservationDto>> Project = r => new ReservationDto(
        r.Id,
        r.Code,
        r.ClientId,
        r.Client.FirstName + " " + r.Client.LastName,
        r.Client.Email,
        r.RoomId,
        r.Room.Number,
        r.Room.RoomType.Name,
        r.CheckIn,
        r.CheckOut,
        r.Guests,
        r.Status,
        r.TotalAmount,
        r.QrToken,
        r.CreatedAt);

    private readonly IUnitOfWork _unitOfWork;

    public DashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var reservations = _unitOfWork.Repository<Reservation>().Query();
        var payments = _unitOfWork.Repository<Payment>().Query();
        var rooms = _unitOfWork.Repository<Room>().Query();
        var alerts = _unitOfWork.Repository<Alert>().Query();

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var totalReservations = await reservations.CountAsync(cancellationToken);
        var activeReservations = await reservations.CountAsync(
            r => r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.CheckedIn, cancellationToken);
        var activeClients = await _unitOfWork.Repository<Client>().Query().CountAsync(cancellationToken);
        var totalRooms = await rooms.CountAsync(cancellationToken);
        var availableRooms = await rooms.CountAsync(r => r.IsActive && r.Status == RoomStatus.Available, cancellationToken);
        var occupiedRooms = await rooms.CountAsync(r => r.Status == RoomStatus.Occupied, cancellationToken);

        var todayRevenue = await payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= today && p.PaidAt < tomorrow)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0;
        var monthRevenue = await payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= monthStart && p.PaidAt < tomorrow)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0;
        var outstanding = await payments
            .Where(p => p.Status == PaymentStatus.Pending)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0;

        var unreadAlerts = await alerts.CountAsync(a => !a.IsRead, cancellationToken);
        var recent = await reservations
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .Select(Project)
            .ToListAsync(cancellationToken);

        return new DashboardDto(
            totalReservations,
            activeReservations,
            activeClients,
            totalRooms,
            availableRooms,
            occupiedRooms,
            todayRevenue,
            monthRevenue,
            outstanding,
            unreadAlerts,
            recent);
    }

    public async Task<IReadOnlyList<MonthlyRevenueDto>> GetMonthlyRevenueAsync(int year, CancellationToken cancellationToken = default)
    {
        var rows = await _unitOfWork.Repository<Payment>()
            .Query()
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt.HasValue && p.PaidAt!.Value.Year == year)
            .GroupBy(p => p.PaidAt!.Value.Month)
            .Select(g => new
            {
                Month = g.Key,
                Revenue = g.Sum(p => p.Amount),
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var monthNames = CultureInfo.CurrentCulture.DateTimeFormat;
        return rows
            .OrderBy(r => r.Month)
            .Select(r => new MonthlyRevenueDto(year, r.Month, monthNames.GetMonthName(r.Month), r.Revenue, r.Count))
            .ToList();
    }

    public async Task<IReadOnlyList<OccupancyDto>> GetOccupancyAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var totalRooms = await _unitOfWork.Repository<Room>().Query().CountAsync(r => r.IsActive, cancellationToken);
        if (totalRooms == 0)
        {
            return Array.Empty<OccupancyDto>();
        }

        var reservations = _unitOfWork.Repository<Reservation>().Query();
        var result = new List<OccupancyDto>();

        for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
        {
            var current = date;
            var occupied = await reservations.CountAsync(
                r => r.Status != ReservationStatus.Cancelled && r.CheckIn <= current && r.CheckOut > current,
                cancellationToken);

            result.Add(new OccupancyDto(
                date,
                totalRooms,
                occupied,
                Math.Round(occupied * 100.0 / totalRooms, 1)));
        }

        return result;
    }
}
