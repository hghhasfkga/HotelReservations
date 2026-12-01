using System.Linq.Expressions;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class RoomService : IRoomService
{
    private static readonly Expression<Func<RoomType, RoomTypeDto>> ProjectType = t => new RoomTypeDto(
        t.Id,
        t.Name,
        t.Description,
        t.Capacity,
        t.BasePrice,
        t.SizeSqm,
        t.IsActive,
        t.Rooms.Count,
        t.Images.Select(i => new RoomImageDto(i.Id, i.RoomTypeId, i.FileName, i.Url, i.Caption, i.IsPrimary)).ToList(),
        t.SeasonalRates.Select(r => new SeasonalRateDto(r.Id, r.RoomTypeId, r.Name, r.StartDate, r.EndDate, r.Price)).ToList());

    private static readonly Expression<Func<Room, RoomDto>> ProjectRoom = r => new RoomDto(
        r.Id,
        r.Number,
        r.Floor,
        r.RoomTypeId,
        r.RoomType.Name,
        r.Status,
        r.IsActive,
        r.Notes);

    private static readonly Dictionary<string, Expression<Func<RoomType, object>>> TypeSortMap = new()
    {
        ["id"] = x => x.Id,
        ["name"] = x => x.Name,
        ["price"] = x => x.BasePrice,
        ["capacity"] = x => x.Capacity,
        ["active"] = x => x.IsActive
    };

    private static readonly Dictionary<string, Expression<Func<Room, object>>> RoomSortMap = new()
    {
        ["id"] = x => x.Id,
        ["number"] = x => x.Number,
        ["floor"] = x => x.Floor,
        ["status"] = x => x.Status,
        ["type"] = x => x.RoomTypeId
    };

    private readonly IUnitOfWork _unitOfWork;

    public RoomService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<RoomTypeDto>> GetRoomTypesAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<RoomType>()
            .Query()
            .Search(query.Search, x => x.Name, x => x.Description ?? string.Empty)
            .OrderBy(x => x.Id)
            .Sort(query.SortBy, query.Descending, TypeSortMap)
            .Select(ProjectType);

        return await source.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<IReadOnlyList<RoomTypeDto>> GetActiveRoomTypesAsync(CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<RoomType>()
            .Query()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(ProjectType)
            .ToListAsync(cancellationToken);

    public async Task<RoomTypeDto?> GetRoomTypeAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<RoomType>()
            .Query()
            .Where(x => x.Id == id)
            .Select(ProjectType)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<RoomTypeDto> CreateRoomTypeAsync(RoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var type = new RoomType
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            Capacity = Math.Max(1, request.Capacity),
            BasePrice = request.BasePrice,
            SizeSqm = request.SizeSqm,
            IsActive = request.IsActive
        };

        var repository = _unitOfWork.Repository<RoomType>();
        await repository.AddAsync(type, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetRoomTypeAsync(type.Id, cancellationToken) ?? MapType(type);
    }

    public async Task UpdateRoomTypeAsync(int id, RoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<RoomType>();
        var type = await repository.GetByIdAsync(id, cancellationToken)
                   ?? throw new AppException("Type de chambre introuvable.");

        type.Name = request.Name.Trim();
        type.Description = request.Description;
        type.Capacity = Math.Max(1, request.Capacity);
        type.BasePrice = request.BasePrice;
        type.SizeSqm = request.SizeSqm;
        type.IsActive = request.IsActive;

        repository.Update(type);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteRoomTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<RoomType>();
        var type = await repository.GetByIdAsync(id, cancellationToken)
                   ?? throw new AppException("Type de chambre introuvable.");

        if (await _unitOfWork.Repository<Room>().Query().AnyAsync(r => r.RoomTypeId == id, cancellationToken))
        {
            throw new AppException("Impossible de supprimer ce type : des chambres l'utilisent.");
        }

        repository.Remove(type);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<RoomDto>> GetRoomsAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<Room>()
            .Query()
            .Search(query.Search, x => x.Number, x => x.RoomType.Name)
            .OrderBy(x => x.Id)
            .Sort(query.SortBy, query.Descending, RoomSortMap)
            .Select(ProjectRoom);

        return await source.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<RoomDto?> GetRoomAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Room>()
            .Query()
            .Where(x => x.Id == id)
            .Select(ProjectRoom)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<RoomDto> CreateRoomAsync(RoomRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _unitOfWork.Repository<Room>()
            .Query()
            .AnyAsync(r => r.Number.ToLower() == request.Number.Trim().ToLower(), cancellationToken);
        if (exists)
        {
            throw new AppException("Une chambre avec ce numéro existe déjà.");
        }

        var room = new Room
        {
            Number = request.Number.Trim(),
            Floor = request.Floor,
            RoomTypeId = request.RoomTypeId,
            Status = request.Status,
            IsActive = request.IsActive,
            Notes = request.Notes
        };

        var repository = _unitOfWork.Repository<Room>();
        await repository.AddAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetRoomAsync(room.Id, cancellationToken) ?? MapRoom(room);
    }

    public async Task UpdateRoomAsync(int id, RoomRequest request, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Room>();
        var room = await repository.GetByIdAsync(id, cancellationToken)
                   ?? throw new AppException("Chambre introuvable.");

        room.Number = request.Number.Trim();
        room.Floor = request.Floor;
        room.RoomTypeId = request.RoomTypeId;
        room.Status = request.Status;
        room.IsActive = request.IsActive;
        room.Notes = request.Notes;

        repository.Update(room);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SetRoomStatusAsync(int id, RoomStatus status, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Room>();
        var room = await repository.GetByIdAsync(id, cancellationToken)
                   ?? throw new AppException("Chambre introuvable.");

        room.Status = status;
        repository.Update(room);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteRoomAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Room>();
        var room = await repository.GetByIdAsync(id, cancellationToken)
                   ?? throw new AppException("Chambre introuvable.");

        if (await _unitOfWork.Repository<Reservation>().Query().AnyAsync(r => r.RoomId == id, cancellationToken))
        {
            throw new AppException("Impossible de supprimer cette chambre : des réservations l'utilisent.");
        }

        repository.Remove(room);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoomImageDto>> GetImagesAsync(int roomTypeId, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<RoomImage>()
            .Query()
            .Where(x => x.RoomTypeId == roomTypeId)
            .OrderBy(x => x.IsPrimary ? 0 : 1)
            .Select(x => new RoomImageDto(x.Id, x.RoomTypeId, x.FileName, x.Url, x.Caption, x.IsPrimary))
            .ToListAsync(cancellationToken);

    public async Task<RoomImageDto> AddImageAsync(RoomImageRequest request, CancellationToken cancellationToken = default)
    {
        var image = new RoomImage
        {
            RoomTypeId = request.RoomTypeId,
            FileName = request.FileName.Trim(),
            Url = request.Url,
            Caption = request.Caption,
            IsPrimary = request.IsPrimary
        };

        var repository = _unitOfWork.Repository<RoomImage>();
        await repository.AddAsync(image, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RoomImageDto(image.Id, image.RoomTypeId, image.FileName, image.Url, image.Caption, image.IsPrimary);
    }

    public async Task DeleteImageAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<RoomImage>();
        var image = await repository.GetByIdAsync(id, cancellationToken)
                    ?? throw new AppException("Image introuvable.");
        repository.Remove(image);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SeasonalRateDto>> GetRatesAsync(int roomTypeId, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<SeasonalRate>()
            .Query()
            .Where(x => x.RoomTypeId == roomTypeId)
            .OrderBy(x => x.StartDate)
            .Select(x => new SeasonalRateDto(x.Id, x.RoomTypeId, x.Name, x.StartDate, x.EndDate, x.Price))
            .ToListAsync(cancellationToken);

    public async Task<SeasonalRateDto> AddRateAsync(SeasonalRateRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EndDate < request.StartDate)
        {
            throw new AppException("La date de fin doit être postérieure à la date de début.");
        }

        var rate = new SeasonalRate
        {
            RoomTypeId = request.RoomTypeId,
            Name = request.Name.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Price = request.Price
        };

        var repository = _unitOfWork.Repository<SeasonalRate>();
        await repository.AddAsync(rate, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new SeasonalRateDto(rate.Id, rate.RoomTypeId, rate.Name, rate.StartDate, rate.EndDate, rate.Price);
    }

    public async Task DeleteRateAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<SeasonalRate>();
        var rate = await repository.GetByIdAsync(id, cancellationToken)
                   ?? throw new AppException("Tarif introuvable.");
        repository.Remove(rate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AvailableRoomDto>> SearchAvailableAsync(
        DateTime checkIn,
        DateTime checkOut,
        int guests,
        CancellationToken cancellationToken = default)
    {
        if (checkOut <= checkIn)
        {
            throw new AppException("La date de sortie doit être postérieure à la date d'arrivée.");
        }

        var rows = await _unitOfWork.Repository<Room>()
            .Query()
            .Where(r =>
                r.IsActive &&
                r.RoomType.IsActive &&
                r.RoomType.Capacity >= guests &&
                r.Status != RoomStatus.Maintenance &&
                !r.Reservations.Any(res =>
                    res.Status != ReservationStatus.Cancelled &&
                    res.CheckIn < checkOut &&
                    res.CheckOut > checkIn))
            .OrderBy(r => r.RoomType.BasePrice)
            .ThenBy(r => r.Number)
            .Select(r => new
            {
                r.Id,
                r.Number,
                r.RoomTypeId,
                TypeName = r.RoomType.Name,
                Capacity = r.RoomType.Capacity,
                r.Status
            })
            .ToListAsync(cancellationToken);

        var result = new List<AvailableRoomDto>(rows.Count);
        foreach (var row in rows)
        {
            var price = await GetNightlyPriceAsync(row.RoomTypeId, checkIn, cancellationToken);
            result.Add(new AvailableRoomDto(
                row.Id, row.Number, row.RoomTypeId, row.TypeName, row.Capacity, price, row.Status));
        }

        return result;
    }

    public async Task<decimal> GetNightlyPriceAsync(int roomTypeId, DateTime date, CancellationToken cancellationToken = default)
    {
        var seasonal = await _unitOfWork.Repository<SeasonalRate>()
            .Query()
            .Where(r => r.RoomTypeId == roomTypeId && r.StartDate <= date && r.EndDate >= date)
            .OrderByDescending(r => r.Price)
            .Select(r => (decimal?)r.Price)
            .FirstOrDefaultAsync(cancellationToken);

        if (seasonal.HasValue)
        {
            return seasonal.Value;
        }

        return await _unitOfWork.Repository<RoomType>()
            .Query()
            .Where(t => t.Id == roomTypeId)
            .Select(t => t.BasePrice)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static RoomTypeDto MapType(RoomType t) => new(
        t.Id, t.Name, t.Description, t.Capacity, t.BasePrice, t.SizeSqm, t.IsActive, t.Rooms.Count,
        t.Images.Select(i => new RoomImageDto(i.Id, i.RoomTypeId, i.FileName, i.Url, i.Caption, i.IsPrimary)).ToList(),
        t.SeasonalRates.Select(r => new SeasonalRateDto(r.Id, r.RoomTypeId, r.Name, r.StartDate, r.EndDate, r.Price)).ToList());

    private static RoomDto MapRoom(Room r) => new(
        r.Id, r.Number, r.Floor, r.RoomTypeId, r.RoomType.Name, r.Status, r.IsActive, r.Notes);
}
