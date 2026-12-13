using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IServiceProvider _services;
    private readonly DesktopSession _session;
    private readonly IDataExchangeService _exchange;
    private IServiceScope? _scope;

    [ObservableProperty] private ObservableObject? currentViewModel;

    public string WelcomeText => $"Connecté : {_session.UserName} ({string.Join(", ", _session.Roles)})";

    public bool IsAdmin => _session.IsAdmin;

    public MainViewModel(IServiceProvider services, DesktopSession session, IDataExchangeService exchange)
    {
        _services = services;
        _session = session;
        _exchange = exchange;
        Navigate<DashboardViewModel>();
    }

    [RelayCommand] private void ShowDashboard() => Navigate<DashboardViewModel>();
    [RelayCommand] private void ShowClients() => Navigate<ClientsViewModel>();
    [RelayCommand] private void ShowRooms() => Navigate<RoomsViewModel>();
    [RelayCommand] private void ShowReservations() => Navigate<ReservationsViewModel>();
    [RelayCommand] private void ShowPayments() => Navigate<PaymentsViewModel>();
    [RelayCommand] private void ShowEmployees() => Navigate<EmployeesViewModel>();
    [RelayCommand] private void ShowUsers() => Navigate<UsersViewModel>();
    [RelayCommand] private void ShowAlerts() => Navigate<AlertsViewModel>();

    [RelayCommand]
    private async Task ExportClientsAsync()
    {
        var path = FileDialogService.PickSaveFile("clients.xlsx", "Excel|*.xlsx|CSV|*.csv");
        if (path is null)
        {
            return;
        }

        var format = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? FileFormat.Csv : FileFormat.Excel;
        var bytes = await _exchange.ExportClientsAsync(format);
        await File.WriteAllBytesAsync(path, bytes);
        MessageBox.Show("Exportation terminée.", "Hôtel Reservation");
    }

    [RelayCommand]
    private async Task ImportClientsAsync()
    {
        var path = FileDialogService.PickOpenFile("CSV|*.csv|Excel|*.xlsx");
        if (path is null)
        {
            return;
        }

        var format = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? FileFormat.Csv : FileFormat.Excel;
        await using var stream = File.OpenRead(path);
        var count = await _exchange.ImportClientsAsync(stream, format);
        MessageBox.Show($"{count} client(s) importé(s).", "Hôtel Reservation");
    }

    [RelayCommand]
    private async Task ExportReservationsAsync()
    {
        var path = FileDialogService.PickSaveFile("reservations.xlsx", "Excel|*.xlsx|CSV|*.csv");
        if (path is null)
        {
            return;
        }

        var format = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? FileFormat.Csv : FileFormat.Excel;
        var bytes = await _exchange.ExportReservationsAsync(format);
        await File.WriteAllBytesAsync(path, bytes);
        MessageBox.Show("Exportation terminée.", "Hôtel Reservation");
    }

    [RelayCommand]
    private async Task ImportReservationsAsync()
    {
        var path = FileDialogService.PickOpenFile("CSV|*.csv|Excel|*.xlsx");
        if (path is null)
        {
            return;
        }

        var format = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? FileFormat.Csv : FileFormat.Excel;
        await using var stream = File.OpenRead(path);
        var count = await _exchange.ImportReservationsAsync(stream, format);
        MessageBox.Show($"{count} réservation(s) importée(s).", "Hôtel Reservation");
    }

    [RelayCommand]
    private void Logout()
    {
        _session.Clear();
        App.ShowLogin();
        foreach (var window in System.Windows.Application.Current.Windows.OfType<Window>().Where(x => x is MainWindow).ToList())
        {
            window.Close();
        }
    }

    private void Navigate<T>() where T : ObservableObject
    {
        _scope?.Dispose();
        _scope = _services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        CurrentViewModel = _scope.ServiceProvider.GetRequiredService<T>();
    }

    public void Dispose() => _scope?.Dispose();
}
