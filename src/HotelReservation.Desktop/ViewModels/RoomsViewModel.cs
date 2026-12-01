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

public sealed partial class RoomsViewModel : ObservableObject
{
    private readonly IRoomService _rooms;

    [ObservableProperty] private ObservableCollection<RoomTypeDto> roomTypes = new();
    [ObservableProperty] private ObservableCollection<RoomDto> rooms = new();
    [ObservableProperty] private ObservableCollection<RoomTypeDto> activeRoomTypes = new();
    [ObservableProperty] private ObservableCollection<RoomImageDto> images = new();
    [ObservableProperty] private ObservableCollection<SeasonalRateDto> rates = new();
    [ObservableProperty] private ObservableCollection<AvailableRoomDto> availableRooms = new();

    [ObservableProperty] private RoomTypeDto? selectedRoomType;
    [ObservableProperty] private RoomDto? selectedRoom;
    [ObservableProperty] private RoomTypeDto? selectedFormRoomType;
    [ObservableProperty] private RoomImageDto? selectedImage;
    [ObservableProperty] private SeasonalRateDto? selectedRate;

    [ObservableProperty] private string search = string.Empty;
    [ObservableProperty] private int page = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private string status = string.Empty;

    [ObservableProperty] private int editingTypeId;
    [ObservableProperty] private string typeName = string.Empty;
    [ObservableProperty] private string? typeDescription;
    [ObservableProperty] private int capacity = 2;
    [ObservableProperty] private decimal basePrice;
    [ObservableProperty] private decimal? sizeSqm;
    [ObservableProperty] private bool isTypeActive = true;

    [ObservableProperty] private int editingRoomId;
    [ObservableProperty] private string roomNumber = string.Empty;
    [ObservableProperty] private int floor;
    [ObservableProperty] private RoomStatus selectedRoomStatus = RoomStatus.Available;
    [ObservableProperty] private bool isRoomActive = true;
    [ObservableProperty] private string? roomNotes;

    [ObservableProperty] private string imageFileName = string.Empty;
    [ObservableProperty] private string? imageUrl;
    [ObservableProperty] private string? imageCaption;
    [ObservableProperty] private bool imageIsPrimary;

    [ObservableProperty] private string rateName = string.Empty;
    [ObservableProperty] private DateTime rateStartDate = DateTime.Today;
    [ObservableProperty] private DateTime rateEndDate = DateTime.Today.AddMonths(1);
    [ObservableProperty] private decimal ratePrice;

    [ObservableProperty] private DateTime availabilityCheckIn = DateTime.Today.AddDays(1);
    [ObservableProperty] private DateTime availabilityCheckOut = DateTime.Today.AddDays(3);
    [ObservableProperty] private int availabilityGuests = 2;

    public Array RoomStatuses { get; } = Enum.GetValues<RoomStatus>();

    public RoomsViewModel(IRoomService rooms)
    {
        _rooms = rooms;
        _ = LoadAsync();
    }

    partial void OnSearchChanged(string value)
    {
        Page = 1;
        _ = LoadAsync();
    }

    partial void OnSelectedRoomTypeChanged(RoomTypeDto? value) => _ = LoadTypeDetailsAsync(value);

    partial void OnSelectedRoomChanged(RoomDto? value)
    {
        if (value is null)
        {
            return;
        }

        EditingRoomId = value.Id;
        RoomNumber = value.Number;
        Floor = value.Floor;
        SelectedRoomStatus = value.Status;
        IsRoomActive = value.IsActive;
        RoomNotes = value.Notes;
        SelectedFormRoomType = ActiveRoomTypes.FirstOrDefault(x => x.Id == value.RoomTypeId);
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            var previousTypeId = SelectedRoomType?.Id;
            var types = await _rooms.GetRoomTypesAsync(new PagedQuery
            {
                Page = Page,
                PageSize = 20,
                Search = Search,
                SortBy = "name"
            });

            RoomTypes = new ObservableCollection<RoomTypeDto>(types.Items);
            TotalPages = Math.Max(1, types.TotalPages);
            SelectedRoomType = RoomTypes.FirstOrDefault(x => x.Id == previousTypeId);

            var active = await _rooms.GetActiveRoomTypesAsync();
            ActiveRoomTypes = new ObservableCollection<RoomTypeDto>(active);
            if (SelectedFormRoomType is null)
            {
                SelectedFormRoomType = ActiveRoomTypes.FirstOrDefault();
            }

            await LoadRoomsAsync();
            Status = $"{types.TotalCount} type(s) de chambre, {active.Count} actif(s).";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private void NewType()
    {
        EditingTypeId = 0;
        TypeName = string.Empty;
        TypeDescription = null;
        Capacity = 2;
        BasePrice = 0;
        SizeSqm = null;
        IsTypeActive = true;
        SelectedRoomType = null;
    }

    [RelayCommand]
    private void EditType()
    {
        if (SelectedRoomType is null)
        {
            return;
        }

        EditingTypeId = SelectedRoomType.Id;
        TypeName = SelectedRoomType.Name;
        TypeDescription = SelectedRoomType.Description;
        Capacity = SelectedRoomType.Capacity;
        BasePrice = SelectedRoomType.BasePrice;
        SizeSqm = SelectedRoomType.SizeSqm;
        IsTypeActive = SelectedRoomType.IsActive;
    }

    [RelayCommand]
    private async Task SaveTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(TypeName))
        {
            Status = "Le nom du type de chambre est obligatoire.";
            return;
        }

        try
        {
            var request = new RoomTypeRequest(
                TypeName.Trim(),
                string.IsNullOrWhiteSpace(TypeDescription) ? null : TypeDescription.Trim(),
                Capacity,
                BasePrice,
                SizeSqm,
                IsTypeActive);

            if (EditingTypeId == 0)
            {
                var created = await _rooms.CreateRoomTypeAsync(request);
                await LoadAsync();
                SelectedRoomType = RoomTypes.FirstOrDefault(x => x.Id == created.Id);
                Status = "Type de chambre créé.";
            }
            else
            {
                await _rooms.UpdateRoomTypeAsync(EditingTypeId, request);
                await LoadAsync();
                Status = "Type de chambre mis à jour.";
            }

            EditingTypeId = 0;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task DeleteTypeAsync()
    {
        if (SelectedRoomType is null ||
            MessageBox.Show($"Supprimer le type « {SelectedRoomType.Name} » ?", "Chambres & tarifs",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _rooms.DeleteRoomTypeAsync(SelectedRoomType.Id);
            NewType();
            await LoadAsync();
            Status = "Type de chambre supprimé.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private void NewRoom()
    {
        EditingRoomId = 0;
        RoomNumber = string.Empty;
        Floor = 0;
        SelectedRoomStatus = RoomStatus.Available;
        IsRoomActive = true;
        RoomNotes = null;
        SelectedRoom = null;
        SelectedFormRoomType = ActiveRoomTypes.FirstOrDefault();
    }

    [RelayCommand]
    private async Task SaveRoomAsync()
    {
        if (string.IsNullOrWhiteSpace(RoomNumber) || SelectedFormRoomType is null)
        {
            Status = "Numéro et type de chambre sont obligatoires.";
            return;
        }

        try
        {
            var request = new RoomRequest(
                RoomNumber.Trim(),
                Floor,
                SelectedFormRoomType.Id,
                SelectedRoomStatus,
                IsRoomActive,
                string.IsNullOrWhiteSpace(RoomNotes) ? null : RoomNotes.Trim());

            if (EditingRoomId == 0)
            {
                await _rooms.CreateRoomAsync(request);
                Status = "Chambre créée.";
            }
            else
            {
                await _rooms.UpdateRoomAsync(EditingRoomId, request);
                Status = "Chambre mise à jour.";
            }

            await LoadRoomsAsync();
            NewRoom();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task DeleteRoomAsync()
    {
        if (SelectedRoom is null ||
            MessageBox.Show($"Supprimer la chambre {SelectedRoom.Number} ?", "Chambres & tarifs",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _rooms.DeleteRoomAsync(SelectedRoom.Id);
            await LoadRoomsAsync();
            NewRoom();
            Status = "Chambre supprimée.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private void PickImage()
    {
        var path = FileDialogService.PickOpenFile("Images|*.png;*.jpg;*.jpeg;*.webp|All files|*.*");
        if (path is null)
        {
            return;
        }

        ImageFileName = System.IO.Path.GetFileName(path);
        ImageUrl = path;
    }

    [RelayCommand]
    private async Task AddImageAsync()
    {
        if (SelectedRoomType is null || string.IsNullOrWhiteSpace(ImageFileName))
        {
            Status = "Sélectionnez un type et un fichier image.";
            return;
        }

        try
        {
            await _rooms.AddImageAsync(new RoomImageRequest(
                SelectedRoomType.Id,
                ImageFileName.Trim(),
                string.IsNullOrWhiteSpace(ImageUrl) ? null : ImageUrl.Trim(),
                string.IsNullOrWhiteSpace(ImageCaption) ? null : ImageCaption.Trim(),
                ImageIsPrimary));

            ImageFileName = string.Empty;
            ImageUrl = null;
            ImageCaption = null;
            ImageIsPrimary = false;
            await LoadTypeDetailsAsync(SelectedRoomType);
            Status = "Image ajoutée.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task DeleteImageAsync()
    {
        if (SelectedImage is null)
        {
            return;
        }

        try
        {
            await _rooms.DeleteImageAsync(SelectedImage.Id);
            if (SelectedRoomType is not null)
            {
                await LoadTypeDetailsAsync(SelectedRoomType);
            }
            Status = "Image supprimée.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task AddRateAsync()
    {
        if (SelectedRoomType is null || string.IsNullOrWhiteSpace(RateName))
        {
            Status = "Sélectionnez un type et saisissez un nom de tarif.";
            return;
        }

        try
        {
            await _rooms.AddRateAsync(new SeasonalRateRequest(
                SelectedRoomType.Id,
                RateName.Trim(),
                RateStartDate,
                RateEndDate,
                RatePrice));

            RateName = string.Empty;
            RatePrice = 0;
            if (SelectedRoomType is not null)
            {
                await LoadTypeDetailsAsync(SelectedRoomType);
            }
            Status = "Tarif saisonnier ajouté.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task DeleteRateAsync()
    {
        if (SelectedRate is null)
        {
            return;
        }

        try
        {
            await _rooms.DeleteRateAsync(SelectedRate.Id);
            if (SelectedRoomType is not null)
            {
                await LoadTypeDetailsAsync(SelectedRoomType);
            }
            Status = "Tarif supprimé.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    [RelayCommand]
    private async Task SearchAvailabilityAsync()
    {
        try
        {
            var rooms = await _rooms.SearchAvailableAsync(
                AvailabilityCheckIn,
                AvailabilityCheckOut,
                Math.Max(1, AvailabilityGuests));
            AvailableRooms = new ObservableCollection<AvailableRoomDto>(rooms);
            Status = $"{rooms.Count} chambre(s) disponible(s).";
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

    private async Task LoadRoomsAsync()
    {
        var result = await _rooms.GetRoomsAsync(new PagedQuery
        {
            Page = 1,
            PageSize = 100,
            Search = Search,
            SortBy = "number"
        });
        Rooms = new ObservableCollection<RoomDto>(result.Items);
    }

    private async Task LoadTypeDetailsAsync(RoomTypeDto? value)
    {
        Images = new ObservableCollection<RoomImageDto>();
        Rates = new ObservableCollection<SeasonalRateDto>();
        if (value is null)
        {
            return;
        }

        try
        {
            var images = await _rooms.GetImagesAsync(value.Id);
            var rates = await _rooms.GetRatesAsync(value.Id);
            Images = new ObservableCollection<RoomImageDto>(images);
            Rates = new ObservableCollection<SeasonalRateDto>(rates);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private static void ShowError(Exception exception)
        => MessageBox.Show(exception.Message, "Chambres & tarifs", MessageBoxButton.OK, MessageBoxImage.Warning);
}
