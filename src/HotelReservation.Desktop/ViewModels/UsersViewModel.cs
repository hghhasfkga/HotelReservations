using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Desktop.Services;
using HotelReservation.Domain.Enums;
using System.Collections.ObjectModel;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class UsersViewModel : ObservableObject
{
    private readonly IAuthService _auth;
    private readonly IEmployeeService _employees;
    private readonly DesktopSession _session;

    [ObservableProperty] private ObservableCollection<UserAccountDto> users = new();
    [ObservableProperty] private ObservableCollection<EmployeeDto> availableEmployees = new();
    [ObservableProperty] private UserAccountDto? selectedUser;
    [ObservableProperty] private EmployeeDto? selectedEmployee;
    [ObservableProperty] private string status = string.Empty;
    [ObservableProperty] private string fullName = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private string selectedRole = nameof(UserRole.Receptionist);

    public IReadOnlyList<string> Roles { get; } = new[]
    {
        nameof(UserRole.Admin),
        nameof(UserRole.Manager),
        nameof(UserRole.Receptionist)
    };

    public UsersViewModel(IAuthService auth, IEmployeeService employees, DesktopSession session)
    {
        _auth = auth;
        _employees = employees;
        _session = session;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            Users = new ObservableCollection<UserAccountDto>(await _auth.GetStaffUsersAsync());

            var employees = await _employees.GetAllAsync(new PagedQuery
            {
                PageSize = 200,
                SortBy = "name"
            });
            AvailableEmployees = new ObservableCollection<EmployeeDto>(
                employees.Items.Where(e => e.UserId is null));

            Status = $"{Users.Count} utilisateur(s) du personnel.";
        }
        catch (Exception exception)
        {
            Status = exception.Message;
        }
    }

    [RelayCommand]
    private void New()
    {
        FullName = string.Empty;
        Email = string.Empty;
        Password = string.Empty;
        SelectedRole = nameof(UserRole.Receptionist);
        SelectedEmployee = null;
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(FullName) ||
            string.IsNullOrWhiteSpace(Email) ||
            string.IsNullOrWhiteSpace(Password))
        {
            MessageBox.Show(
                "Renseignez le nom complet, l'email et le mot de passe.",
                "Utilisateurs",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (Password.Length < 6)
        {
            MessageBox.Show(
                "Le mot de passe doit contenir au moins 6 caractères.",
                "Utilisateurs",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            var result = await _auth.CreateStaffUserAsync(new CreateStaffUserRequest(
                FullName,
                Email,
                Password,
                SelectedRole,
                SelectedEmployee?.Id));

            if (!result.Succeeded)
            {
                MessageBox.Show(
                    result.Error ?? "Création impossible.",
                    "Utilisateurs",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            New();
            await LoadAsync();
            Status = $"Utilisateur {result.Email} créé.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Utilisateurs", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedUser is null)
        {
            return;
        }

        if (SelectedUser.Id == _session.UserId)
        {
            MessageBox.Show(
                "Vous ne pouvez pas désactiver votre propre compte.",
                "Utilisateurs",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _auth.SetUserActiveAsync(SelectedUser.Id, !SelectedUser.IsActive);
            var label = SelectedUser.IsActive ? "désactivé" : "activé";
            await LoadAsync();
            Status = $"Utilisateur {label}.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Utilisateurs", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
