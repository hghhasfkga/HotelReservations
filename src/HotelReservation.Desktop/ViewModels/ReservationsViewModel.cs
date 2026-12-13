using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;
using HotelReservation.Domain.Enums;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class ReservationsViewModel : ObservableObject
{
    private readonly IReservationService _reservations;
    private readonly IClientService _clients;
    private readonly IRoomService _rooms;
    private readonly IDataExchangeService _exchange;
    private readonly IEmailService _emails;
    private readonly DesktopSession _session;

    [ObservableProperty] private ObservableCollection<ReservationDto> reservations = new();
    [ObservableProperty] private ObservableCollection<ClientDto> clients = new();
    [ObservableProperty] private ObservableCollection<AvailableRoomDto> availableRooms = new();

    [ObservableProperty] private ReservationDto? selectedReservation;
    [ObservableProperty] private ReservationDetailsDto? details;
    [ObservableProperty] private byte[]? qrImage;

    [ObservableProperty] private string search = string.Empty;
    [ObservableProperty] private DateTime? fromFilter;
    [ObservableProperty] private DateTime? toFilter;
    [ObservableProperty] private FilterOption<ReservationStatus>? selectedStatusOption;
    [ObservableProperty] private SortOption? selectedSortOption;
    [ObservableProperty] private int page = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private string status = string.Empty;

    [ObservableProperty] private ClientDto? selectedClient;
    [ObservableProperty] private AvailableRoomDto? selectedAvailableRoom;
    [ObservableProperty] private DateTime checkIn = DateTime.Today.AddDays(1);
    [ObservableProperty] private DateTime checkOut = DateTime.Today.AddDays(3);
    [ObservableProperty] private int guests = 2;
    [ObservableProperty] private string? notes;
    [ObservableProperty] private string emailRecipient = string.Empty;

    public IReadOnlyList<FilterOption<ReservationStatus>> StatusOptions { get; } = BuildStatusOptions();

    public IReadOnlyList<SortOption> SortOptions { get; } = new[]
    {
        new SortOption("Plus récentes", "created", true),
        new SortOption("Code (A-Z)", "code"),
        new SortOption("Client (A-Z)", "client"),
        new SortOption("Arrivée (proche)", "checkin"),
        new SortOption("Montant (décroissant)", "amount", true),
        new SortOption("Statut", "status")
    };

    public ReservationsViewModel(
        IReservationService reservations,
        IClientService clients,
        IRoomService rooms,
        IDataExchangeService exchange,
        IEmailService emails,
        DesktopSession session)
    {
        _reservations = reservations;
        _clients = clients;
        _rooms = rooms;
        _exchange = exchange;
        _emails = emails;
        _session = session;
        SelectedSortOption = SortOptions[0];
    }

    partial void OnSearchChanged(string value) => ResetAndLoad();

    partial void OnSelectedSortOptionChanged(SortOption? value) => ResetAndLoad();

    partial void OnFromFilterChanged(DateTime? value) => ResetAndLoad();

    partial void OnToFilterChanged(DateTime? value) => ResetAndLoad();

    partial void OnSelectedStatusOptionChanged(FilterOption<ReservationStatus>? value) => ResetAndLoad();

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            var result = await _reservations.GetAllAsync(new ReservationQuery
            {
                Page = Page,
                PageSize = 20,
                Search = Search,
                SortBy = SelectedSortOption?.Key ?? "created",
                Descending = SelectedSortOption?.Descending ?? true,
                Status = SelectedStatusOption?.Value,
                From = FromFilter,
                To = ToFilter
            });

            Reservations = new ObservableCollection<ReservationDto>(result.Items);
            TotalPages = Math.Max(1, result.TotalPages);
            Status = $"{result.TotalCount} réservation(s).";

            if (Clients.Count == 0)
            {
                await LoadClientsAsync();
            }
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand]
    private void NewReservation()
    {
        SelectedReservation = null;
        Details = null;
        QrImage = null;
        SelectedAvailableRoom = null;
        AvailableRooms = new ObservableCollection<AvailableRoomDto>();
        CheckIn = DateTime.Today.AddDays(1);
        CheckOut = DateTime.Today.AddDays(3);
        Guests = 2;
        Notes = null;
    }

    [RelayCommand]
    private async Task SearchAvailabilityAsync()
    {
        try
        {
            var available = await _rooms.SearchAvailableAsync(CheckIn, CheckOut, Math.Max(1, Guests));
            AvailableRooms = new ObservableCollection<AvailableRoomDto>(available);
            SelectedAvailableRoom = AvailableRooms.FirstOrDefault();
            Status = $"{available.Count} chambre(s) disponible(s).";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (SelectedClient is null || SelectedAvailableRoom is null)
        {
            Status = "Sélectionnez un client et une chambre disponible.";
            return;
        }

        try
        {
            var created = await _reservations.CreateAsync(
                new CreateReservationRequest(
                    SelectedClient.Id,
                    SelectedAvailableRoom.RoomId,
                    CheckIn,
                    CheckOut,
                    Math.Max(1, Guests),
                    string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()),
                _session.UserId);

            Status = $"Réservation {created.Code} créée.";
            NewReservation();
            await LoadAsync();
            SelectedReservation = Reservations.FirstOrDefault(x => x.Id == created.Id);
            await LoadDetailsAsync(created.Id);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task OpenDetailsAsync()
    {
        if (SelectedReservation is null)
        {
            return;
        }

        try
        {
            await LoadDetailsAsync(SelectedReservation.Id);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task ConfirmAsync()
        => await ChangeStatusAsync(id => _reservations.ConfirmAsync(id), "Réservation confirmée.");

    [RelayCommand]
    private async Task CheckInAsync()
        => await ChangeStatusAsync(id => _reservations.CheckInAsync(id), "Check-in effectué.");

    [RelayCommand]
    private async Task CheckOutAsync()
        => await ChangeStatusAsync(id => _reservations.CheckOutAsync(id), "Check-out effectué.");

    [RelayCommand]
    private async Task CancelAsync()
    {
        if (SelectedReservation is null ||
            MessageBox.Show($"Annuler la réservation {SelectedReservation.Code} ?", "Réservations",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        await ChangeStatusAsync(id => _reservations.CancelAsync(id), "Réservation annulée.");
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedReservation is null ||
            MessageBox.Show($"Supprimer définitivement la réservation {SelectedReservation.Code} ?", "Réservations",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var id = SelectedReservation.Id;
            await _reservations.DeleteAsync(id);
            if (Details?.Id == id)
            {
                Details = null;
                QrImage = null;
            }
            await LoadAsync();
            Status = "Réservation supprimée.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task SavePdfAsync()
    {
        if (SelectedReservation is null)
        {
            return;
        }

        try
        {
            var path = FileDialogService.PickSaveFile(
                $"Bon-{SelectedReservation.Code}.pdf", "PDF|*.pdf");
            if (path is null)
            {
                return;
            }

            var bytes = await _reservations.GetPdfAsync(SelectedReservation.Id);
            await File.WriteAllBytesAsync(path, bytes);
            Status = "Bon de réservation enregistré.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task SaveQrAsync()
    {
        if (SelectedReservation is null)
        {
            return;
        }

        try
        {
            var path = FileDialogService.PickSaveFile(
                $"QR-{SelectedReservation.Code}.png", "PNG|*.png");
            if (path is null)
            {
                return;
            }

            var bytes = QrImage ?? await _reservations.GetQrCodeAsync(SelectedReservation.Id);
            await File.WriteAllBytesAsync(path, bytes);
            Status = "QR Code enregistré.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task SendEmailAsync()
    {
        if (SelectedReservation is null)
        {
            return;
        }

        try
        {
            await LoadDetailsAsync(SelectedReservation.Id);
            if (Details is null)
            {
                return;
            }

            var recipient = string.IsNullOrWhiteSpace(EmailRecipient)
                ? Details.Client.Email
                : EmailRecipient.Trim();
            var pdf = await _reservations.GetPdfAsync(Details.Id);
            await _emails.SendReservationConfirmationAsync(recipient, Details.Client.FullName, Details, pdf);
            Status = string.IsNullOrWhiteSpace(recipient)
                ? "Destinataire manquant."
                : $"Email préparé pour {recipient}.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            var path = FileDialogService.PickSaveFile("reservations.xlsx", "Excel|*.xlsx|CSV|*.csv");
            if (path is null)
            {
                return;
            }

            var format = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                ? FileFormat.Csv
                : FileFormat.Excel;
            var bytes = await _exchange.ExportReservationsAsync(format);
            await File.WriteAllBytesAsync(path, bytes);
            Status = "Exportation terminée.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        try
        {
            var path = FileDialogService.PickOpenFile("CSV|*.csv|Excel|*.xlsx");
            if (path is null)
            {
                return;
            }

            var format = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                ? FileFormat.Csv
                : FileFormat.Excel;
            await using var stream = File.OpenRead(path);
            var count = await _exchange.ImportReservationsAsync(stream, format);
            await LoadAsync();
            Status = $"{count} réservation(s) importée(s).";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task MarkExpiredAsync()
    {
        try
        {
            var count = await _reservations.MarkExpiredPendingAsync();
            await LoadAsync();
            Status = $"{count} réservation(s) expirée(s) annulée(s).";
        }
        catch (Exception exception)
        {
            ShowError(exception);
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

    private void ResetAndLoad()
    {
        Page = 1;
        _ = LoadAsync();
    }

    private async Task LoadClientsAsync()
    {
        var lookup = await _clients.GetLookupAsync();
        Clients = new ObservableCollection<ClientDto>(lookup);
        SelectedClient = Clients.FirstOrDefault();
    }

    private async Task LoadDetailsAsync(int id)
    {
        Details = await _reservations.GetDetailsAsync(id);
        QrImage = Details is null ? null : await _reservations.GetQrCodeAsync(id);
        if (Details is not null && string.IsNullOrWhiteSpace(EmailRecipient))
        {
            EmailRecipient = Details.Client.Email;
        }
    }

    private async Task ChangeStatusAsync(Func<int, Task<ReservationDto>> operation, string successMessage)
    {
        if (SelectedReservation is null)
        {
            return;
        }

        try
        {
            var id = SelectedReservation.Id;
            await operation(id);
            await LoadAsync();
            SelectedReservation = Reservations.FirstOrDefault(x => x.Id == id);
            if (SelectedReservation is not null)
            {
                await LoadDetailsAsync(id);
            }
            Status = successMessage;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private static IReadOnlyList<FilterOption<ReservationStatus>> BuildStatusOptions()
    {
        var options = new List<FilterOption<ReservationStatus>>
        {
            new("Tous les statuts", null)
        };
        options.AddRange(Enum.GetValues<ReservationStatus>().Select(x =>
            new FilterOption<ReservationStatus>(StatusLabel(x), x)));
        return options;
    }

    private static string StatusLabel(ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "En attente",
        ReservationStatus.Confirmed => "Confirmée",
        ReservationStatus.CheckedIn => "En séjour",
        ReservationStatus.CheckedOut => "Terminée",
        ReservationStatus.Cancelled => "Annulée",
        _ => status.ToString()
    };

    private static void ShowError(Exception exception)
        => MessageBox.Show(exception.Message, "Réservations", MessageBoxButton.OK, MessageBoxImage.Warning);
}
