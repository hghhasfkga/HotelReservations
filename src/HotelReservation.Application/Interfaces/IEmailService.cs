using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IEmailService
{
    Task SendReservationConfirmationAsync(
        string toEmail,
        string fullName,
        ReservationDetailsDto reservation,
        byte[] pdfBytes,
        CancellationToken cancellationToken = default);
}
