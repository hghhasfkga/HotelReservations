using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IPaymentService
{
    Task<PagedResult<PaymentDto>> GetAllAsync(PagedQuery query, int? reservationId, CancellationToken cancellationToken = default);
    Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PaymentDto> CreateAsync(PaymentRequest request, CancellationToken cancellationToken = default);
    Task<PaymentDto> MarkAsPaidAsync(int id, string? transactionReference, CancellationToken cancellationToken = default);
    Task<PaymentDto> RefundAsync(int id, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
