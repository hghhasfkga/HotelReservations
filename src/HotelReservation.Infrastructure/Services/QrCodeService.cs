using HotelReservation.Application.Interfaces;
using QRCoder;

namespace HotelReservation.Infrastructure.Services;

public sealed class QrCodeService : IQrCodeService
{
    public byte[] Generate(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(20);
    }
}
