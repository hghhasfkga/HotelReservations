namespace HotelReservation.Application.Interfaces;

public interface IQrCodeService
{
    byte[] Generate(string payload);
}
