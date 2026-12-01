using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using System.Collections.ObjectModel;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly IDashboardService _dashboard;
    private readonly IAlertService _alerts;

    [ObservableProperty] private DashboardDto? stats;
    [ObservableProperty] private ObservableCollection<AlertDto> alerts = new();
    [ObservableProperty] private string status = string.Empty;

    public DashboardViewModel(IDashboardService dashboard, IAlertService alerts)
    {
        _dashboard = dashboard;
        _alerts = alerts;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    [RelayCommand]
    private async Task MarkAllReadAsync()
    {
        await _alerts.MarkAllAsReadAsync();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            Stats = await _dashboard.GetAsync();
            var paged = await _alerts.GetAllAsync(new PagedQuery { PageSize = 8 }, true);
            Alerts = new ObservableCollection<AlertDto>(paged.Items);
            Status = "Données à jour.";
        }
        catch (Exception exception)
        {
            Status = exception.Message;
            MessageBox.Show(exception.Message, "Tableau de bord", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
