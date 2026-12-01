using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Enums;
using System.Collections.ObjectModel;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class AlertsViewModel : ObservableObject
{
    private readonly IAlertService _alerts;

    [ObservableProperty] private ObservableCollection<AlertDto> alerts = new();
    [ObservableProperty] private AlertDto? selectedAlert;
    [ObservableProperty] private bool unreadOnly = true;
    [ObservableProperty] private string title = string.Empty;
    [ObservableProperty] private string message = string.Empty;
    [ObservableProperty] private AlertLevel level = AlertLevel.Info;
    [ObservableProperty] private string status = string.Empty;

    public Array Levels { get; } = Enum.GetValues<AlertLevel>();

    public AlertsViewModel(IAlertService alerts)
    {
        _alerts = alerts;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        var result = await _alerts.GetAllAsync(new PagedQuery { PageSize = 50 }, UnreadOnly);
        Alerts = new ObservableCollection<AlertDto>(result.Items);
        Status = $"{result.TotalCount} alerte(s)";
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(Message)) return;
        await _alerts.CreateAsync(new AlertRequest(Title, Message, Level));
        Title = Message = string.Empty;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task MarkAsReadAsync()
    {
        if (SelectedAlert is null) return;
        await _alerts.MarkAsReadAsync(SelectedAlert.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task MarkAllAsReadAsync()
    {
        await _alerts.MarkAllAsReadAsync();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedAlert is null) return;
        await _alerts.DeleteAsync(SelectedAlert.Id);
        await LoadAsync();
    }
}
