using System.Linq.Expressions;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class ClientService : IClientService
{
    private static readonly Expression<Func<Client, ClientDto>> Project = c => new ClientDto(
        c.Id,
        c.FirstName,
        c.LastName,
        c.Email,
        c.Phone,
        c.IdentityNumber,
        c.Address,
        c.City,
        c.CreatedAt);

    private static readonly Dictionary<string, Expression<Func<Client, object>>> SortMap = new()
    {
        ["id"] = x => x.Id,
        ["name"] = x => x.LastName,
        ["email"] = x => x.Email,
        ["phone"] = x => x.Phone,
        ["created"] = x => x.CreatedAt
    };

    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuthService _auth;

    public ClientService(IUnitOfWork unitOfWork, IAuthService auth)
    {
        _unitOfWork = unitOfWork;
        _auth = auth;
    }

    public async Task<PagedResult<ClientDto>> GetAllAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<Client>()
            .Query()
            .Search(query.Search, x => x.FirstName, x => x.LastName, x => x.Email, x => x.Phone)
            .OrderBy(x => x.Id)
            .Sort(query.SortBy, query.Descending, SortMap)
            .Select(Project);

        return await source.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<IReadOnlyList<ClientDto>> GetLookupAsync(CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Client>()
            .Query()
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .Select(Project)
            .ToListAsync(cancellationToken);

    public async Task<ClientDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Client>()
            .Query()
            .Where(x => x.Id == id)
            .Select(Project)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ClientCreationResult> CreateAsync(CreateClientRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureEmailIsUniqueAsync(request.Email, null, cancellationToken);

        var client = new Client
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone ?? string.Empty,
            IdentityNumber = request.IdentityNumber,
            Address = request.Address,
            City = request.City
        };

        var repository = _unitOfWork.Repository<Client>();
        await repository.AddAsync(client, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (!request.CreateWebAccount)
        {
            return new ClientCreationResult(Map(client), false, null, null);
        }

        var account = await _auth.CreateClientAccountAsync(new CreateClientAccountRequest(
            client.Id,
            client.FirstName + " " + client.LastName,
            client.Email,
            client.Phone,
            request.Password), cancellationToken);

        if (!account.Succeeded)
        {
            repository.Remove(client);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AppException(account.Error ?? "Impossible de creer le compte web du client.");
        }

        return new ClientCreationResult(Map(client), true, account.Email, account.Password);
    }

    public async Task UpdateAsync(int id, UpdateClientRequest request, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Client>();
        var client = await repository.GetByIdAsync(id, cancellationToken)
                     ?? throw new AppException("Client introuvable.");

        await EnsureEmailIsUniqueAsync(request.Email, id, cancellationToken);

        client.FirstName = request.FirstName.Trim();
        client.LastName = request.LastName.Trim();
        client.Email = request.Email.Trim();
        client.Phone = request.Phone ?? string.Empty;
        client.IdentityNumber = request.IdentityNumber;
        client.Address = request.Address;
        client.City = request.City;

        repository.Update(client);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Client>();
        var client = await repository.GetByIdAsync(id, cancellationToken)
                     ?? throw new AppException("Client introuvable.");

        if (await _unitOfWork.Repository<Reservation>().Query().AnyAsync(r => r.ClientId == id, cancellationToken))
        {
            throw new AppException("Impossible de supprimer ce client : des réservations lui sont associées.");
        }

        await _auth.DeleteClientAccountAsync(id, cancellationToken);

        repository.Remove(client);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureEmailIsUniqueAsync(string email, int? ignoreId, CancellationToken cancellationToken)
    {
        var exists = await _unitOfWork.Repository<Client>()
            .Query()
            .AnyAsync(c => c.Email.ToLower() == email.Trim().ToLower() && (!ignoreId.HasValue || c.Id != ignoreId.Value), cancellationToken);

        if (exists)
        {
            throw new AppException("Un client avec cet email existe déjà.");
        }
    }

    private static ClientDto Map(Client c) => new(
        c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.IdentityNumber, c.Address, c.City, c.CreatedAt);
}
