using System.Linq.Expressions;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class PaymentService : IPaymentService
{
    private static readonly Expression<Func<Payment, PaymentDto>> Project = p => new PaymentDto(
        p.Id,
        p.ReservationId,
        p.Reservation.Code,
        p.Amount,
        p.Method,
        p.Status,
        p.TransactionReference,
        p.PaidAt,
        p.CreatedAt);

    private static readonly Dictionary<string, Expression<Func<Payment, object>>> SortMap = new()
    {
        ["id"] = x => x.Id,
        ["amount"] = x => x.Amount,
        ["status"] = x => x.Status,
        ["method"] = x => x.Method,
        ["paid"] = x => x.PaidAt ?? DateTime.MinValue,
        ["created"] = x => x.CreatedAt
    };

    private readonly IUnitOfWork _unitOfWork;

    public PaymentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<PaymentDto>> GetAllAsync(
        PagedQuery query,
        int? reservationId,
        CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<Payment>().Query();

        if (reservationId.HasValue)
        {
            source = source.Where(p => p.ReservationId == reservationId.Value);
        }

        var paged = source
            .Search(query.Search, p => p.Reservation.Code, p => p.TransactionReference ?? string.Empty)
            .OrderByDescending(p => p.CreatedAt)
            .Sort(query.SortBy, query.Descending, SortMap)
            .Select(Project);

        return await paged.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Payment>()
            .Query()
            .Where(p => p.Id == id)
            .Select(Project)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PaymentDto> CreateAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
        {
            throw new AppException("Le montant du paiement doit être positif.");
        }

        if (!await _unitOfWork.Repository<Reservation>().Query().AnyAsync(r => r.Id == request.ReservationId, cancellationToken))
        {
            throw new AppException("Réservation introuvable.");
        }

        var payment = new Payment
        {
            ReservationId = request.ReservationId,
            Amount = request.Amount,
            Method = request.Method,
            Status = PaymentStatus.Pending,
            TransactionReference = request.TransactionReference,
            Notes = request.Notes
        };

        var repository = _unitOfWork.Repository<Payment>();
        await repository.AddAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(payment.Id, cancellationToken) ?? throw new AppException("Paiement introuvable.");
    }

    public async Task<PaymentDto> MarkAsPaidAsync(int id, string? transactionReference, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Payment>();
        var payment = await repository.GetByIdAsync(id, cancellationToken)
                      ?? throw new AppException("Paiement introuvable.");

        if (payment.Status == PaymentStatus.Refunded)
        {
            throw new AppException("Un paiement remboursé ne peut pas être marqué comme payé.");
        }

        payment.Status = PaymentStatus.Paid;
        payment.PaidAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(transactionReference))
        {
            payment.TransactionReference = transactionReference;
        }

        repository.Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken) ?? throw new AppException("Paiement introuvable.");
    }

    public async Task<PaymentDto> RefundAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Payment>();
        var payment = await repository.GetByIdAsync(id, cancellationToken)
                      ?? throw new AppException("Paiement introuvable.");

        payment.Status = PaymentStatus.Refunded;
        repository.Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken) ?? throw new AppException("Paiement introuvable.");
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Payment>();
        var payment = await repository.GetByIdAsync(id, cancellationToken)
                      ?? throw new AppException("Paiement introuvable.");
        repository.Remove(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
