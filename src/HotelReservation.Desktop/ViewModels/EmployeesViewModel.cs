using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using System.Collections.ObjectModel;
using System.Windows;

namespace HotelReservation.Desktop.ViewModels;

public sealed partial class EmployeesViewModel : ObservableObject
{
    private readonly IEmployeeService _employees;

    [ObservableProperty] private ObservableCollection<EmployeeDto> employees = new();
    [ObservableProperty] private EmployeeDto? selectedEmployee;
    [ObservableProperty] private string status = string.Empty;
    [ObservableProperty] private int editingId;
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string position = string.Empty;
    [ObservableProperty] private string phone = string.Empty;
    [ObservableProperty] private bool isActive = true;

    public EmployeesViewModel(IEmployeeService employees)
    {
        _employees = employees;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            var result = await _employees.GetAllAsync(new PagedQuery { PageSize = 50, SortBy = "name" });
            Employees = new ObservableCollection<EmployeeDto>(result.Items);
            Status = $"{result.TotalCount} employé(s)";
        }
        catch (Exception exception)
        {
            Status = exception.Message;
        }
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedEmployee is null) return;
        EditingId = SelectedEmployee.Id;
        FirstName = SelectedEmployee.FirstName;
        LastName = SelectedEmployee.LastName;
        Position = SelectedEmployee.Position;
        Phone = SelectedEmployee.Phone ?? string.Empty;
        IsActive = SelectedEmployee.IsActive;
    }

    [RelayCommand]
    private void New()
    {
        EditingId = 0;
        FirstName = LastName = Position = Phone = string.Empty;
        IsActive = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (EditingId == 0)
            {
                await _employees.CreateAsync(new CreateEmployeeRequest(FirstName, LastName, Position, Phone, IsActive));
            }
            else
            {
                await _employees.UpdateAsync(EditingId, new UpdateEmployeeRequest(FirstName, LastName, Position, Phone, IsActive));
            }

            New();
            await LoadAsync();
            Status = "Employé enregistré.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Employés", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedEmployee is null) return;
        await _employees.DeleteAsync(SelectedEmployee.Id);
        await LoadAsync();
    }
}
