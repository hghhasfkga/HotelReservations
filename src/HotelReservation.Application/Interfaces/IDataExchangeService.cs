using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IDataExchangeService
{
    Task<byte[]> ExportClientsAsync(FileFormat format, CancellationToken cancellationToken = default);
    Task<byte[]> ExportReservationsAsync(FileFormat format, CancellationToken cancellationToken = default);
    Task<int> ImportClientsAsync(Stream file, FileFormat format, CancellationToken cancellationToken = default);
    Task<int> ImportReservationsAsync(Stream file, FileFormat format, CancellationToken cancellationToken = default);
}
