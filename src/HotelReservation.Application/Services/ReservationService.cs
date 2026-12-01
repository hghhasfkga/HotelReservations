using System.Linq.Expressions;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelReservation.Application.Services;

public sealed class ReservationService : IReservationService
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

    private static readonly Dictionary<string, Expression<Func<Reservation, object>>> SortMap = new()
    {
        ["id"] = x => x.Id,
        ["code"] = x => x.Code,
        ["client"] = x => x.Client.LastName,
        ["checkin"] = x => x.CheckIn,
        ["checkout"] = x => x.CheckOut,
        ["status"] = x => x.Status,
        ["amount"] = x => x.TotalAmount,
        ["created"] = x => x.CreatedAt
    };

    private readonly IUnitOfWork _unitOfWork;
    private readonly IRoomService _roomService;
    private readonly IAlertService _alerts;
    private readonly IQrCodeService _qrCodes;
    private readonly IReportService _reports;
    private readonly IEmailService _emails;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(
        IUnitOfWork unitOfWork,
        IRoomService roomService,
        IAlertService alerts,
        IQrCodeService qrCodes,
        IReportService reports,
        IEmailService emails,
        ILogger<ReservationService> logger)
    {
        _unitOfWork = unitOfWork;
        _roomService = roomService;
        _alerts = alerts;
        _qrCodes = qrCodes;
        _reports = reports;
        _emails = emails;
        _logger = logger;
    }

    public async Task<PagedResult<ReservationDto>> GetAllAsync(ReservationQuery query, CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<Reservation>().Query();

        if (query.ClientId.HasValue)
        {
            source = source.Where(r => r.ClientId == query.ClientId.Value);
        }

        if (query.Status.HasValue)
        {
            source = source.Where(r => r.Status == query.Status.Value);
        }

        if (query.From.HasValue)
        {
            source = source.Where(r => r.CheckIn >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            source = source.Where(r => r.CheckIn <= query.To.Value);
        }

        var paged = source
            .Search(query.Search, r => r.Code, r => r.Client.FirstName, r => r.Client.LastName, r => r.Room.Number)
            .OrderByDescending(r => r.CreatedAt)
            .Sort(query.SortBy, query.Descending, SortMap)
            .Select(Project);

        return await paged.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<PagedResult<ReservationDto>> GetByClientAsync(int clientId, PagedQuery query, CancellationToken cancellationToken = default)
        => await GetAllAsync(new ReservationQuery
        {
            ClientId = clientId,
            Page = query.Page,
            PageSize = query.PageSize,
            Search = query.Search,
            SortBy = query.SortBy,
            Descending = query.Descending
        }, cancellationToken);

    public async Task<ReservationDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Reservation>()
            .Query()
            .Where(r => r.Id == id)
            .Select(Project)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ReservationDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Reservation>()
            .Query()
            .Where(r => r.Id == id)
            .Select(r => new ReservationDetailsDto(
                r.Id,
                r.Code,
                new ClientDto(
                    r.Client.Id, r.Client.FirstName, r.Client.LastName, r.Client.Email, r.Client.Phone,
                    r.Client.IdentityNumber, r.Client.Address, r.Client.City, r.Client.CreatedAt),
                r.Room.Number,
                r.Room.RoomType.Name,
                r.Room.Floor,
                r.CheckIn,
                r.CheckOut,
                r.Guests,
                r.Status,
                r.TotalAmount,
                r.Notes,
                r.QrToken,
                r.Payments.Select(p => new PaymentDto(
                    p.Id, p.ReservationId, p.Reservation.Code, p.Amount, p.Method, p.Status,
                    p.TransactionReference, p.PaidAt, p.CreatedAt)).ToList(),
                r.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ReservationDto> CreateAsync(
        CreateReservationRequest request,
        int? createdByUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.CheckOut <= request.CheckIn)
        {
            throw new AppException("La date de sortie doit être postérieure à la date d'arrivée.");
        }

        if (request.Guests < 1)
        {
            throw new AppException("Le nombre de clients doit être au moins 1.");
        }

        var clientExists = await _unitOfWork.Repository<Client>()
            .Query()
            .AnyAsync(c => c.Id == request.ClientId, cancellationToken);
        if (!clientExists)
        {
            throw new AppException("Client introuvable.");
        }

        var room = await _unitOfWork.Repository<Room>()
            .Query()
            .Where(r => r.Id == request.RoomId)
            .Select(r => new { r.Id, r.Number, r.RoomTypeId, Capacity = r.RoomType.Capacity })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Chambre introuvable.");

        if (request.Guests > room.Capacity)
        {
            throw new AppException($"Cette chambre ne peut accueillir que {room.Capacity} personne(s).");
        }

        var overlapping = await _unitOfWork.Repository<Reservation>()
            .Query()
            .AnyAsync(r =>
                r.RoomId == request.RoomId &&
                r.Status != ReservationStatus.Cancelled &&
                r.CheckIn < request.CheckOut &&
                r.CheckOut > request.CheckIn,
                cancellationToken);
        if (overlapping)
        {
            throw new AppException("La chambre n'est pas disponible sur cette période.");
        }

        var nights = Math.Max(1, (request.CheckOut.Date - request.CheckIn.Date).Days);
        decimal total = 0;
        for (var i = 0; i < nights; i++)
        {
            total += await _roomService.GetNightlyPriceAsync(room.RoomTypeId, request.CheckIn.Date.AddDays(i), cancellationToken);
        }

        var code = $"RES-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var reservation = new Reservation
        {
            Code = code,
            ClientId = request.ClientId,
            RoomId = request.RoomId,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            Guests = request.Guests,
            Status = ReservationStatus.Pending,
            TotalAmount = total,
            Notes = request.Notes,
            QrToken = Guid.NewGuid().ToString("N"),
            CreatedByUserId = createdByUserId
        };

        var repository = _unitOfWork.Repository<Reservation>();
        await repository.AddAsync(reservation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _alerts.CreateAsync(new AlertRequest(
            "Nouvelle réservation",
            $"Réservation {code} - chambre {room.Number} du {request.CheckIn:dd/MM/yyyy} au {request.CheckOut:dd/MM/yyyy}.",
            AlertLevel.Info,
            reservation.Id), cancellationToken);

        await SendConfirmationAsync(reservation.Id, cancellationToken);

        return await GetByIdAsync(reservation.Id, cancellationToken)
               ?? throw new AppException("La réservation créée est introuvable.");
    }

    public async Task<ReservationDto> ConfirmAsync(int id, CancellationToken cancellationToken = default)
    {
        var dto = await ChangeStatusAsync(
            id,
            new[] { ReservationStatus.Pending },
            ReservationStatus.Confirmed,
            r => r.ConfirmedAt = DateTime.UtcNow,
            cancellationToken);

        await _alerts.CreateAsync(new AlertRequest(
            "Réservation confirmée",
            $"La réservation {dto.Code} a été confirmée.",
            AlertLevel.Info,
            id), cancellationToken);

        return dto;
    }

    public async Task<ReservationDto> CheckInAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservations = _unitOfWork.Repository<Reservation>();
        var reservation = await reservations.GetByIdAsync(id, cancellationToken)
                          ?? throw new AppException("Réservation introuvable.");

        if (reservation.Status != ReservationStatus.Confirmed)
        {
            throw new AppException("Seule une réservation confirmée peut faire l'objet d'un check-in.");
        }

        var rooms = _unitOfWork.Repository<Room>();
        var room = await rooms.GetByIdAsync(reservation.RoomId, cancellationToken);
        if (room is not null)
        {
            room.Status = RoomStatus.Occupied;
            rooms.Update(room);
        }

        reservation.Status = ReservationStatus.CheckedIn;
        reservations.Update(reservation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _alerts.CreateAsync(new AlertRequest(
            "Check-in effectué",
            $"Le client de la réservation {reservation.Code} est installé.",
            AlertLevel.Info,
            id), cancellationToken);

        return await GetByIdAsync(id, cancellationToken) ?? throw new AppException("Réservation introuvable.");
    }

    public async Task<ReservationDto> CheckOutAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservations = _unitOfWork.Repository<Reservation>();
        var reservation = await reservations.GetByIdAsync(id, cancellationToken)
                          ?? throw new AppException("Réservation introuvable.");

        if (reservation.Status != ReservationStatus.CheckedIn)
        {
            throw new AppException("Seule une réservation en cours peut faire l'objet d'un check-out.");
        }

        var rooms = _unitOfWork.Repository<Room>();
        var room = await rooms.GetByIdAsync(reservation.RoomId, cancellationToken);
        if (room is not null)
        {
            room.Status = RoomStatus.Cleaning;
            rooms.Update(room);
        }

        reservation.Status = ReservationStatus.CheckedOut;
        reservations.Update(reservation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _alerts.CreateAsync(new AlertRequest(
            "Check-out effectué",
            $"La chambre de la réservation {reservation.Code} doit être nettoyée.",
            AlertLevel.Warning,
            id), cancellationToken);

        return await GetByIdAsync(id, cancellationToken) ?? throw new AppException("Réservation introuvable.");
    }

    public async Task<ReservationDto> CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        var dto = await ChangeStatusAsync(
            id,
            new[] { ReservationStatus.Pending, ReservationStatus.Confirmed },
            ReservationStatus.Cancelled,
            r => r.CancelledAt = DateTime.UtcNow,
            cancellationToken);

        await _alerts.CreateAsync(new AlertRequest(
            "Réservation annulée",
            $"La réservation {dto.Code} a été annulée.",
            AlertLevel.Warning,
            id), cancellationToken);

        return dto;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Reservation>();
        var reservation = await repository.GetByIdAsync(id, cancellationToken)
                          ?? throw new AppException("Réservation introuvable.");
        repository.Remove(reservation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<byte[]> GetQrCodeAsync(int id, CancellationToken cancellationToken = default)
    {
        var details = await GetDetailsAsync(id, cancellationToken)
                      ?? throw new AppException("Réservation introuvable.");
        return _qrCodes.Generate(BuildQrPayload(details));
    }

    public async Task<byte[]> GetPdfAsync(int id, CancellationToken cancellationToken = default)
    {
        var details = await GetDetailsAsync(id, cancellationToken)
                      ?? throw new AppException("Réservation introuvable.");
        var qr = _qrCodes.Generate(BuildQrPayload(details));
        return _reports.GenerateReservationPdf(details, qr);
    }

    public async Task<int> MarkExpiredPendingAsync(CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Reservation>();
        var expired = await repository.Query()
            .Where(r => r.Status == ReservationStatus.Pending && r.CheckOut < DateTime.Today)
            .ToListAsync(cancellationToken);

        foreach (var reservation in expired)
        {
            reservation.Status = ReservationStatus.Cancelled;
            reservation.CancelledAt = DateTime.UtcNow;
            repository.Update(reservation);
        }

        if (expired.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return expired.Count;
    }

    private async Task SendConfirmationAsync(int reservationId, CancellationToken cancellationToken)
    {
        try
        {
            var details = await GetDetailsAsync(reservationId, cancellationToken);
            if (details is null)
            {
                return;
            }

            var qr = _qrCodes.Generate(BuildQrPayload(details));
            var pdf = _reports.GenerateReservationPdf(details, qr);
            await _emails.SendReservationConfirmationAsync(
                details.Client.Email, details.Client.FullName, details, pdf, cancellationToken);
        }
        catch (Exception exception)
        {
            // La réservation reste valide même si le serveur SMTP est indisponible.
            _logger.LogError(exception, "Échec de l'envoi de l'email pour la réservation {ReservationId}", reservationId);
        }
    }

    private async Task<ReservationDto> ChangeStatusAsync(
        int id,
        ReservationStatus[] allowed,
        ReservationStatus target,
        Action<Reservation> mutate,
        CancellationToken cancellationToken)
    {
        var repository = _unitOfWork.Repository<Reservation>();
        var reservation = await repository.GetByIdAsync(id, cancellationToken)
                          ?? throw new AppException("Réservation introuvable.");

        if (!allowed.Contains(reservation.Status))
        {
            throw new AppException($"Transition impossible depuis le statut {reservation.Status}.");
        }

        reservation.Status = target;
        mutate(reservation);
        repository.Update(reservation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken) ?? throw new AppException("Réservation introuvable.");
    }

    private static string BuildQrPayload(ReservationDetailsDto details)
        => $"HOTEL|{details.Code}|{details.QrToken}|{details.CheckIn:yyyy-MM-dd}|{details.CheckOut:yyyy-MM-dd}";
}
