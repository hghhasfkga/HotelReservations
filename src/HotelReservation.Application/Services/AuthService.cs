using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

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

        if (await _userManager.IsLockedOutAsync(user))
        {
            return AuthResult.Failure("Ce compte est désactivé. Contactez un administrateur.");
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

    public async Task<ClientAccountResult> CreateClientAccountAsync(
        CreateClientAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return ClientAccountResult.Failure("Un compte avec cet email existe deja.");
        }

        var password = string.IsNullOrWhiteSpace(request.Password)
            ? GeneratePassword()
            : request.Password;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.Phone,
            ClientId = request.ClientId,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return ClientAccountResult.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, nameof(UserRole.Client));
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ClientAccountResult.Failure(string.Join(" ", roleResult.Errors.Select(e => e.Description)));
        }

        return new ClientAccountResult(true, null, email, password);
    }

    public async Task DeleteClientAccountAsync(int clientId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.ClientId == clientId, cancellationToken);

        if (user is not null)
        {
            await _userManager.DeleteAsync(user);
        }
    }

    private static string GeneratePassword()
    {
        const string chars = "abcdefghjkmnpqrstuvwxyz23456789";
        var suffix = new char[6];
        for (var i = 0; i < suffix.Length; i++)
        {
            suffix[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
        }

        return "cA1@" + new string(suffix);
    }

    public async Task<IReadOnlyList<UserAccountDto>> GetStaffUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);

        var employees = await _unitOfWork.Repository<Employee>()
            .Query()
            .Where(e => e.UserId != null)
            .Select(e => new { e.Id, UserId = e.UserId!.Value, e.FirstName, e.LastName })
            .ToListAsync(cancellationToken);

        var employeeByUser = employees.ToDictionary(e => e.UserId);

        var result = new List<UserAccountDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (!roles.Any(role =>
                    role == nameof(UserRole.Admin) ||
                    role == nameof(UserRole.Manager) ||
                    role == nameof(UserRole.Receptionist)))
            {
                continue;
            }

            employeeByUser.TryGetValue(user.Id, out var employee);
            result.Add(new UserAccountDto(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                roles.ToArray(),
                !user.LockoutEnd.HasValue || user.LockoutEnd <= DateTimeOffset.UtcNow,
                employee?.Id,
                employee is null ? null : $"{employee.FirstName} {employee.LastName}"));
        }

        return result;
    }

    public async Task<AuthResult> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role) ||
            role is not (UserRole.Admin or UserRole.Manager or UserRole.Receptionist))
        {
            return AuthResult.Failure("Rôle invalide. Choisissez Admin, Manager ou Receptionist.");
        }

        var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(email))
        {
            return AuthResult.Failure("Le nom complet et l'email sont obligatoires.");
        }

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return AuthResult.Failure("Cet email est déjà utilisé.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return AuthResult.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role.ToString());
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return AuthResult.Failure(string.Join(" ", roleResult.Errors.Select(e => e.Description)));
        }

        if (request.EmployeeId.HasValue)
        {
            var employees = _unitOfWork.Repository<Employee>();
            var employee = await employees.GetByIdAsync(request.EmployeeId.Value, cancellationToken);
            if (employee is not null)
            {
                employee.UserId = user.Id;
                employee.IsActive = true;
                employees.Update(employee);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return new AuthResult(
            true,
            null,
            user.Id,
            user.Email!,
            user.FullName,
            new[] { role.ToString() });
    }

    public async Task SetUserActiveAsync(int userId, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new AppException("Utilisateur introuvable.");

        await _userManager.SetLockoutEnabledAsync(user, true);
        await _userManager.SetLockoutEndDateAsync(
            user,
            isActive ? null : DateTimeOffset.MaxValue);

        var employees = _unitOfWork.Repository<Employee>();
        var employee = await employees.Query()
            .FirstOrDefaultAsync(e => e.UserId == userId, cancellationToken);
        if (employee is not null)
        {
            employee.IsActive = isActive;
            employees.Update(employee);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private static (string First, string Last) SplitName(string fullName)
    {
        var parts = (fullName ?? string.Empty).Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 ? (parts[0], parts[1]) : (parts.FirstOrDefault() ?? string.Empty, string.Empty);
    }
}
