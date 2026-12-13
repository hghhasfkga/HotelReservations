using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;
using HotelReservation.Domain.Enums;
using System.Collections.ObjectModel;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class PaymentsViewModel : ObservableObject
{
    private readonly IPaymentService _payments;
    private readonly IReservationService _reservations;
    private readonly AsyncGate _gate = new();
    private CancellationTokenSource? _searchCts;

    [ObservableProperty] private ObservableCollection<PaymentDto> payments = new();
    [ObservableProperty] private ObservableCollection<ReservationDto> reservations = new();
    [ObservableProperty] private ObservableCollection<FilterOption<int>> reservationOptions = new();

    [ObservableProperty] private PaymentDto? selectedPayment;
    [ObservableProperty] private ReservationDto? selectedReservation;
    [ObservableProperty] private FilterOption<int>? selectedReservationFilter;

    [ObservableProperty] private string search = string.Empty;
    [ObservableProperty] private SortOption? selectedSortOption;
    [ObservableProperty] private int page = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private string status = string.Empty;

    [ObservableProperty] private decimal amount;
    [ObservableProperty] private PaymentMethod selectedPaymentMethod = PaymentMethod.Cash;
    [ObservableProperty] private string? transactionReference;
    [ObservableProperty] private string? paymentNotes;

    public Array PaymentMethods { get; } = Enum.GetValues<PaymentMethod>();

    public IReadOnlyList<SortOption> SortOptions { get; } = new[]
    {
        new SortOption("Plus récents", "created", true),
        new SortOption("Montant (décroissant)", "amount", true),
        new SortOption("Statut", "status"),
        new SortOption("Moyen de paiement", "method"),
        new SortOption("Date de paiement", "paid", true)
    };

    public PaymentsViewModel(IPaymentService payments, IReservationService reservations)
    {
        _payments = payments;
        _reservations = reservations;
        selectedSortOption = SortOptions[0];
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadReservationsAsync();
        await LoadAsync();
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
            var result = await _payments.GetAllAsync(
                new PagedQuery
                {
                    Page = Page,
                    PageSize = 20,
                    Search = Search,
                    SortBy = SelectedSortOption?.Key ?? "created",
                    Descending = SelectedSortOption?.Descending ?? true
                },
                SelectedReservationFilter?.Value);

            Payments = new ObservableCollection<PaymentDto>(result.Items);
            TotalPages = Math.Max(1, result.TotalPages);
            Status = $"{result.TotalCount} paiement(s).";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand]
    private void NewPayment()
    {
        SelectedPayment = null;
        Amount = 0;
        SelectedPaymentMethod = PaymentMethod.Cash;
        TransactionReference = null;
        PaymentNotes = null;
        SelectedReservation = Reservations.FirstOrDefault();
    }

    [RelayCommand]
    private Task CreateAsync() => _gate.RunAsync(CreateCoreAsync);

    private async Task CreateCoreAsync()
    {
        if (SelectedReservation is null || Amount <= 0)
        {
            Status = "Sélectionnez une réservation et saisissez un montant positif.";
            return;
        }

        try
        {
            await _payments.CreateAsync(new PaymentRequest(
                SelectedReservation.Id,
                Amount,
                SelectedPaymentMethod,
                string.IsNullOrWhiteSpace(TransactionReference) ? null : TransactionReference.Trim(),
                string.IsNullOrWhiteSpace(PaymentNotes) ? null : PaymentNotes.Trim()));

            NewPayment();
            await LoadCoreAsync();
            Status = "Paiement créé.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private Task MarkAsPaidAsync() => _gate.RunAsync(MarkAsPaidCoreAsync);

    private async Task MarkAsPaidCoreAsync()
    {
        if (SelectedPayment is null)
        {
            return;
        }

        try
        {
            var reference = string.IsNullOrWhiteSpace(TransactionReference)
                ? SelectedPayment.TransactionReference
                : TransactionReference.Trim();
            await _payments.MarkAsPaidAsync(SelectedPayment.Id, reference);
            await LoadCoreAsync();
            Status = "Paiement marqué comme payé.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private Task RefundAsync() => _gate.RunAsync(RefundCoreAsync);

    private async Task RefundCoreAsync()
    {
        if (SelectedPayment is null ||
            MessageBox.Show($"Rembourser le paiement {SelectedPayment.Id} ?", "Paiements",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _payments.RefundAsync(SelectedPayment.Id);
            await LoadCoreAsync();
            Status = "Paiement remboursé.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private Task DeleteAsync() => _gate.RunAsync(DeleteCoreAsync);

    private async Task DeleteCoreAsync()
    {
        if (SelectedPayment is null ||
            MessageBox.Show($"Supprimer le paiement {SelectedPayment.Id} ?", "Paiements",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _payments.DeleteAsync(SelectedPayment.Id);
            await LoadCoreAsync();
            Status = "Paiement supprimé.";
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

    private Task LoadReservationsAsync() => _gate.RunAsync(LoadReservationsCoreAsync);

    private async Task LoadReservationsCoreAsync()
    {
        try
        {
            var result = await _reservations.GetAllAsync(new ReservationQuery
            {
                Page = 1,
                PageSize = 200,
                SortBy = "created",
                Descending = true
            });

            var previousId = SelectedReservationFilter?.Value;
            Reservations = new ObservableCollection<ReservationDto>(result.Items);

            var options = new List<FilterOption<int>> { new("Toutes les réservations", null) };
            options.AddRange(Reservations.Select(x =>
                new FilterOption<int>($"{x.Code} — {x.ClientName}", x.Id)));
            ReservationOptions = new ObservableCollection<FilterOption<int>>(options);
            SelectedReservationFilter = ReservationOptions.FirstOrDefault(x => x.Value == previousId)
                                        ?? ReservationOptions.First();

            if (SelectedReservation is null)
            {
                SelectedReservation = Reservations.FirstOrDefault();
            }
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private static void ShowError(Exception exception)
        => MessageBox.Show(exception.Message, "Paiements", MessageBoxButton.OK, MessageBoxImage.Warning);
}
