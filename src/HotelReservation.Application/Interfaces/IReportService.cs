using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IReportService
{
    byte[] GenerateReservationPdf(ReservationDetailsDto reservation, byte[] qrCodeBytes);
}
