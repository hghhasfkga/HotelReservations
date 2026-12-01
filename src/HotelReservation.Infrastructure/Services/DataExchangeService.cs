using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Infrastructure.Services;

public sealed class DataExchangeService : IDataExchangeService
{
    private readonly IUnitOfWork _unitOfWork;

    public DataExchangeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<byte[]> ExportClientsAsync(FileFormat format, CancellationToken cancellationToken = default)
    {
        var clients = await _unitOfWork.Repository<Client>()
            .Query()
            .OrderBy(c => c.LastName)
            .ToListAsync(cancellationToken);

        var rows = clients.Select(c => new[]
        {
            c.Id.ToString(CultureInfo.InvariantCulture),
            c.FirstName,
            c.LastName,
            c.Email,
            c.Phone,
            c.IdentityNumber ?? string.Empty,
            c.Address ?? string.Empty,
            c.City ?? string.Empty
        }).ToList();

        return BuildFile(
            format,
            "Clients",
            new[] { "Id", "FirstName", "LastName", "Email", "Phone", "IdentityNumber", "Address", "City" },
            rows);
    }

    public async Task<byte[]> ExportReservationsAsync(FileFormat format, CancellationToken cancellationToken = default)
    {
        var reservations = await _unitOfWork.Repository<Reservation>()
            .Query()
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Code,
                ClientEmail = r.Client.Email,
                RoomNumber = r.Room.Number,
                r.CheckIn,
                r.CheckOut,
                r.Guests,
                r.Status,
                r.TotalAmount
            })
            .ToListAsync(cancellationToken);

        var rows = reservations.Select(r => new[]
        {
            r.Code,
            r.ClientEmail,
            r.RoomNumber,
            r.CheckIn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            r.CheckOut.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            r.Guests.ToString(CultureInfo.InvariantCulture),
            r.Status.ToString(),
            r.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture)
        }).ToList();

        return BuildFile(
            format,
            "Reservations",
            new[] { "Code", "ClientEmail", "RoomNumber", "CheckIn", "CheckOut", "Guests", "Status", "TotalAmount" },
            rows);
    }

    public async Task<int> ImportClientsAsync(Stream file, FileFormat format, CancellationToken cancellationToken = default)
    {
        var records = await ReadRecordsAsync(file, format, cancellationToken);
        var repository = _unitOfWork.Repository<Client>();
        var imported = 0;

        foreach (var record in records)
        {
            var email = Get(record, "email");
            if (string.IsNullOrWhiteSpace(email) ||
                await repository.Query().AnyAsync(c => c.Email.ToLower() == email.ToLower(), cancellationToken))
            {
                continue;
            }

            await repository.AddAsync(new Client
            {
                FirstName = Get(record, "firstname", "first_name", "prenom"),
                LastName = Get(record, "lastname", "last_name", "nom"),
                Email = email,
                Phone = Get(record, "phone", "telephone"),
                IdentityNumber = NullIfEmpty(Get(record, "identitynumber", "identity_number", "cin")),
                Address = NullIfEmpty(Get(record, "address", "adresse")),
                City = NullIfEmpty(Get(record, "city", "ville"))
            }, cancellationToken);

            imported++;
        }

        if (imported > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return imported;
    }

    public async Task<int> ImportReservationsAsync(Stream file, FileFormat format, CancellationToken cancellationToken = default)
    {
        var records = await ReadRecordsAsync(file, format, cancellationToken);
        var reservations = _unitOfWork.Repository<Reservation>();
        var clients = _unitOfWork.Repository<Client>();
        var rooms = _unitOfWork.Repository<Room>();
        var imported = 0;

        foreach (var record in records)
        {
            var code = Get(record, "code");
            var email = Get(record, "clientemail", "client_email", "email");
            var roomNumber = Get(record, "roomnumber", "room_number", "chambre");

            if (string.IsNullOrWhiteSpace(code) ||
                await reservations.Query().AnyAsync(r => r.Code == code, cancellationToken))
            {
                continue;
            }

            var client = await clients.Query().FirstOrDefaultAsync(c => c.Email.ToLower() == email.ToLower(), cancellationToken);
            var room = await rooms.Query().FirstOrDefaultAsync(r => r.Number.ToLower() == roomNumber.ToLower(), cancellationToken);
            if (client is null || room is null ||
                !TryParseDate(Get(record, "checkin", "check_in"), out var checkIn) ||
                !TryParseDate(Get(record, "checkout", "check_out"), out var checkOut) ||
                !int.TryParse(Get(record, "guests"), out var guests))
            {
                continue;
            }

            _ = decimal.TryParse(
                Get(record, "totalamount", "total_amount"),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var total);

            await reservations.AddAsync(new Reservation
            {
                Code = code,
                ClientId = client.Id,
                RoomId = room.Id,
                CheckIn = checkIn,
                CheckOut = checkOut,
                Guests = Math.Max(1, guests),
                TotalAmount = total,
                Status = ReservationStatus.Pending,
                QrToken = Guid.NewGuid().ToString("N")
            }, cancellationToken);

            imported++;
        }

        if (imported > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return imported;
    }

    private static byte[] BuildFile(FileFormat format, string sheetName, string[] headers, IReadOnlyList<string[]> rows)
    {
        if (format == FileFormat.Csv)
        {
            var builder = new StringBuilder();
            builder.AppendLine(string.Join(",", headers.Select(EscapeCsv)));
            foreach (var row in rows)
            {
                builder.AppendLine(string.Join(",", row.Select(EscapeCsv)));
            }

            return new UTF8Encoding(true).GetBytes(builder.ToString());
        }

        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet(sheetName);

        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
            sheet.Cell(1, column + 1).Style.Font.Bold = true;
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            for (var column = 0; column < rows[rowIndex].Length; column++)
            {
                sheet.Cell(rowIndex + 2, column + 1).Value = rows[rowIndex][column];
            }
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static async Task<List<Dictionary<string, string>>> ReadRecordsAsync(
        Stream file,
        FileFormat format,
        CancellationToken cancellationToken)
    {
        var lines = new List<string[]>();

        if (format == FileFormat.Csv)
        {
            using var reader = new StreamReader(file, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var content = await reader.ReadToEndAsync(cancellationToken);
            lines.AddRange(content.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => ParseCsvLine(line.TrimEnd('\r'))));
        }
        else
        {
            using var memory = new MemoryStream();
            await file.CopyToAsync(memory, cancellationToken);
            memory.Position = 0;
            using var workbook = new XLWorkbook(memory);
            var sheet = workbook.Worksheet(1);
            var lastRow = sheet.LastRowUsed();
            if (lastRow is null)
            {
                return new List<Dictionary<string, string>>();
            }

            for (var row = 1; row <= lastRow.RowNumber(); row++)
            {
                var values = new List<string>();
                for (var column = 1; column <= lastRow.LastCellUsed()!.Address.ColumnNumber; column++)
                {
                    values.Add(sheet.Cell(row, column).GetString());
                }

                lines.Add(values.ToArray());
            }
        }

        if (lines.Count == 0)
        {
            return new List<Dictionary<string, string>>();
        }

        var headers = lines[0].Select(h => Normalize(h)).ToArray();
        var records = new List<Dictionary<string, string>>();

        for (var index = 1; index < lines.Count; index++)
        {
            var record = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var column = 0; column < headers.Length; column++)
            {
                if (!string.IsNullOrWhiteSpace(headers[column]))
                {
                    record[headers[column]] = column < lines[index].Length ? lines[index][column] : string.Empty;
                }
            }

            if (record.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                records.Add(record);
            }
        }

        return records;
    }

    private static string Get(Dictionary<string, string> record, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (record.TryGetValue(key, out var value))
            {
                return value ?? string.Empty;
            }
        }

        return string.Empty;
    }

    private static string Normalize(string value)
        => new string((value ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static bool TryParseDate(string value, out DateTime date)
        => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        return text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }

    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (character == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
