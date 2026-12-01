using System.Linq.Expressions;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class AlertService : IAlertService
{
    private static readonly Expression<Func<Alert, AlertDto>> Project = a => new AlertDto(
        a.Id, a.Title, a.Message, a.Level, a.IsRead, a.ReservationId, a.CreatedAt);

    private static readonly Dictionary<string, Expression<Func<Alert, object>>> SortMap = new()
    {
        ["id"] = x => x.Id,
        ["title"] = x => x.Title,
        ["level"] = x => x.Level,
        ["read"] = x => x.IsRead,
        ["created"] = x => x.CreatedAt
    };

    private readonly IUnitOfWork _unitOfWork;

    public AlertService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<AlertDto>> GetAllAsync(
        PagedQuery query,
        bool unreadOnly,
        CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<Alert>().Query();
        if (unreadOnly)
        {
            source = source.Where(a => !a.IsRead);
        }

        var paged = source
            .Search(query.Search, a => a.Title, a => a.Message)
            .OrderByDescending(a => a.CreatedAt)
            .Sort(query.SortBy, query.Descending, SortMap)
            .Select(Project);

        return await paged.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<AlertDto> CreateAsync(AlertRequest request, CancellationToken cancellationToken = default)
    {
        var alert = new Alert
        {
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Level = request.Level,
            ReservationId = request.ReservationId
        };

        var repository = _unitOfWork.Repository<Alert>();
        await repository.AddAsync(alert, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AlertDto(
            alert.Id, alert.Title, alert.Message, alert.Level, alert.IsRead, alert.ReservationId, alert.CreatedAt);
    }

    public async Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Alert>();
        var alert = await repository.GetByIdAsync(id, cancellationToken)
                    ?? throw new AppException("Alerte introuvable.");

        alert.IsRead = true;
        alert.ReadAt = DateTime.UtcNow;
        repository.Update(alert);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Alert>();
        var unread = await repository.Query().Where(a => !a.IsRead).ToListAsync(cancellationToken);
        foreach (var alert in unread)
        {
            alert.IsRead = true;
            alert.ReadAt = DateTime.UtcNow;
            repository.Update(alert);
        }

        if (unread.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Alert>();
        var alert = await repository.GetByIdAsync(id, cancellationToken)
                    ?? throw new AppException("Alerte introuvable.");
        repository.Remove(alert);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
