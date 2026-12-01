using HotelReservation.Application.Dtos;

namespace HotelReservation.Desktop.Services;

public sealed class DesktopSession
{
    public AuthResult? CurrentUser { get; private set; }

    public int UserId => CurrentUser?.UserId ?? 0;

    public bool IsAdmin => CurrentUser?.Roles.Contains("Admin") == true;

    public IReadOnlyList<string> Roles => CurrentUser?.Roles ?? Array.Empty<string>();

    public string UserName => CurrentUser?.FullName ?? string.Empty;

    public void SetUser(AuthResult user) => CurrentUser = user;

    public void Clear() => CurrentUser = null;
}
