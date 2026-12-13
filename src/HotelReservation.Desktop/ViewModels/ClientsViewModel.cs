using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;
using System.Collections.ObjectModel;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class ClientsViewModel : ObservableObject
{
    private readonly IClientService _clients;
    private readonly AsyncGate _gate = new();
    private CancellationTokenSource? _searchCts;

    [ObservableProperty] private ObservableCollection<ClientDto> clients = new();
    [ObservableProperty] private ClientDto? selectedClient;
    [ObservableProperty] private string search = string.Empty;
    [ObservableProperty] private SortOption? selectedSortOption;
    [ObservableProperty] private int page = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private string status = string.Empty;
    [ObservableProperty] private int editingId;
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string phone = string.Empty;
    [ObservableProperty] private string identityNumber = string.Empty;
    [ObservableProperty] private string address = string.Empty;
    [ObservableProperty] private string city = string.Empty;
    [ObservableProperty] private bool createWebAccount = true;
    [ObservableProperty] private string password = string.Empty;

    public IReadOnlyList<SortOption> SortOptions { get; } = new[]
    {
        new SortOption("Nom (A-Z)", "name"),
        new SortOption("Nom (Z-A)", "name", true),
        new SortOption("E-mail (A-Z)", "email"),
        new SortOption("Plus récents", "created", true)
    };

    public ClientsViewModel(IClientService clients)
    {
        _clients = clients;
        SelectedSortOption = SortOptions[0];
    }

    partial void OnSearchChanged(string value)
    {
        Page = 1;
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;
        _ = DebouncedSearchAsync(token);
    }

    private async Task DebouncedSearchAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(300, token);
            await LoadAsync();
        }
        catch (OperationCanceledException)
        {
            // Une nouvelle frappe a relancé la recherche.
        }
    }

    partial void OnSelectedSortOptionChanged(SortOption? value)
    {
        Page = 1;
        _ = LoadAsync();
    }

    [RelayCommand]
    private Task LoadAsync() => _gate.RunAsync(LoadCoreAsync);

    private async Task LoadCoreAsync()
    {
        try
        {
            var result = await _clients.GetAllAsync(new PagedQuery
            {
                Page = Page,
                PageSize = 12,
                Search = Search,
                SortBy = SelectedSortOption?.Key ?? "name",
                Descending = SelectedSortOption?.Descending ?? false
            });
            Clients = new ObservableCollection<ClientDto>(result.Items);
            TotalPages = Math.Max(1, result.TotalPages);
            Status = $"{result.TotalCount} client(s)";
        }
        catch (Exception exception)
        {
            Status = exception.Message;
        }
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedClient is null)
        {
            return;
        }

        EditingId = SelectedClient.Id;
        FirstName = SelectedClient.FirstName;
        LastName = SelectedClient.LastName;
        Email = SelectedClient.Email;
        Phone = SelectedClient.Phone;
        IdentityNumber = SelectedClient.IdentityNumber ?? string.Empty;
        Address = SelectedClient.Address ?? string.Empty;
        City = SelectedClient.City ?? string.Empty;
        CreateWebAccount = false;
        Password = string.Empty;
    }

    [RelayCommand]
    private void New()
    {
        EditingId = 0;
        FirstName = LastName = Email = Phone = IdentityNumber = Address = City = string.Empty;
        CreateWebAccount = true;
        Password = string.Empty;
    }

    [RelayCommand]
    private Task SaveAsync() => _gate.RunAsync(SaveCoreAsync);

    private async Task SaveCoreAsync()
    {
        try
        {
            if (EditingId == 0)
            {
                var result = await _clients.CreateAsync(new CreateClientRequest(
                    FirstName,
                    LastName,
                    Email,
                    Phone,
                    IdentityNumber,
                    Address,
                    City,
                    CreateWebAccount,
                    string.IsNullOrWhiteSpace(Password) ? null : Password));

                if (result.AccountCreated)
                {
                    Status = $"Client créé. Compte web : {result.AccountEmail} / {result.AccountPassword}";
                    MessageBox.Show(
                        $"Client créé.\n\nCompte web :\nE-mail : {result.AccountEmail}\nMot de passe : {result.AccountPassword}\n\nCommuniquez ces identifiants au client.",
                        "Compte client créé",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    Status = "Client créé (sans compte web).";
                }
            }
            else
            {
                await _clients.UpdateAsync(EditingId, new UpdateClientRequest(FirstName, LastName, Email, Phone, IdentityNumber, Address, City));
                Status = "Client mis à jour.";
            }

            New();
            await LoadCoreAsync();
        }
        catch (Exception exception)
        {
            Status = exception.Message;
            MessageBox.Show(exception.Message, "Clients", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private Task DeleteAsync() => _gate.RunAsync(DeleteCoreAsync);

    private async Task DeleteCoreAsync()
    {
        if (SelectedClient is null ||
            MessageBox.Show($"Supprimer {SelectedClient.FullName} ?", "Clients", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _clients.DeleteAsync(SelectedClient.Id);
            Status = "Client supprimé.";
            await LoadCoreAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Clients", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (Page < TotalPages)
        {
            Page++;
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (Page > 1)
        {
            Page--;
            await LoadAsync();
        }
    }
}
