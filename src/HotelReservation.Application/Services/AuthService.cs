using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return AuthResult.Failure("Email ou mot de passe incorrect.");
        }

        if (!await _userManager.IsEmailConfirmedAsync(user))
        {
            return AuthResult.Failure("Veuillez confirmer votre adresse email.");
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        return new AuthResult(true, null, user.Id, user.Email!, user.FullName, roles);
    }

    public async Task<AuthResult> RegisterClientAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        if (await _userManager.FindByEmailAsync(request.Email) is not null)
        {
            return AuthResult.Failure("Cet email est déjà utilisé.");
        }

        var (firstName, lastName) = SplitName(request.FullName);
        var client = new Client
        {
            FirstName = firstName,
            LastName = lastName,
            Email = request.Email.Trim(),
            Phone = request.Phone ?? string.Empty
        };

        var clients = _unitOfWork.Repository<Client>();
        await clients.AddAsync(client, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            FullName = request.FullName.Trim(),
            PhoneNumber = request.Phone,
            ClientId = client.Id,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            clients.Remove(client);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return AuthResult.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await _userManager.AddToRoleAsync(user, nameof(UserRole.Client));

        return new AuthResult(
            true,
            null,
            user.Id,
            user.Email!,
            user.FullName,
            new[] { nameof(UserRole.Client) });
    }

    private static (string First, string Last) SplitName(string fullName)
    {
        var parts = (fullName ?? string.Empty).Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 ? (parts[0], parts[1]) : (parts.FirstOrDefault() ?? string.Empty, string.Empty);
    }
}
