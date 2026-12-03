using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _auth;
    private readonly DesktopSession _session;

    [ObservableProperty] private string email = "admin@hotel.demo";
    [ObservableProperty] private string password = "Admin@123";
    [ObservableProperty] private string error = string.Empty;
    [ObservableProperty] private bool isBusy;

    public event EventHandler? LoginSucceeded;

    public LoginViewModel(IAuthService auth, DesktopSession session)
    {
        _auth = auth;
        _session = session;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        Error = string.Empty;
        IsBusy = true;

        try
        {
            var result = await _auth.LoginAsync(new LoginRequest(Email, Password));
            if (!result.Succeeded)
            {
                Error = result.Error ?? "Connexion impossible.";
                return;
            }

            if (!result.Roles.Contains("Admin") &&
                !result.Roles.Contains("Manager") &&
                !result.Roles.Contains("Receptionist"))
            {
                Error = "Le back-office est réservé au personnel de l'hôtel.";
                return;
            }

            _session.SetUser(result);
            LoginSucceeded?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            Error = exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
