using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Enums;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

[Authorize]
public sealed class ReservationsController : Controller
{
    private readonly IReservationService _reservations;
    private readonly IRoomService _rooms;
    private readonly UserManager<Domain.Entities.ApplicationUser> _userManager;

    public ReservationsController(
        IReservationService reservations,
        IRoomService rooms,
        UserManager<Domain.Entities.ApplicationUser> userManager)
    {
        _reservations = reservations;
        _rooms = rooms;
        _userManager = userManager;
    }

    public async Task<IActionResult> Mine(PagedQuery query, CancellationToken cancellationToken)
    {
        var clientId = await GetClientIdAsync();
        if (clientId is null)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(await _reservations.GetByClientAsync(clientId.Value, query, cancellationToken));
    }

    [Authorize(Roles = "Admin,Manager,Receptionist")]
    public async Task<IActionResult> All(ReservationQuery query, CancellationToken cancellationToken)
    {
        return View(await _reservations.GetAllAsync(query, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? roomId, CancellationToken cancellationToken)
    {
        var model = new CreateReservationViewModel { RoomId = roomId ?? 0 };
        await LoadRoomsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReservationViewModel model, CancellationToken cancellationToken)
    {
        var clientId = await GetClientIdAsync();
        if (clientId is null)
        {
            ModelState.AddModelError(string.Empty, "Votre compte n'est pas associé à un client. Contactez la réception.");
        }

        if (!ModelState.IsValid)
        {
            await LoadRoomsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var reservation = await _reservations.CreateAsync(new CreateReservationRequest(
                clientId!.Value,
                model.RoomId,
                model.CheckIn,
                model.CheckOut,
                model.Guests,
                model.Notes), null, cancellationToken);

            return RedirectToAction(nameof(Details), new { id = reservation.Id });
        }
        catch (AppException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await LoadRoomsAsync(model, cancellationToken);
            return View(model);
        }
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var reservation = await _reservations.GetDetailsAsync(id, cancellationToken);
        if (reservation is null)
        {
            return NotFound();
        }

        var clientId = await GetClientIdAsync();
        var isStaff = User.IsInRole(nameof(UserRole.Admin)) ||
                      User.IsInRole(nameof(UserRole.Manager)) ||
                      User.IsInRole(nameof(UserRole.Receptionist));

        if (!isStaff && reservation.Client.Id != clientId)
        {
            return Forbid();
        }

        return View(reservation);
    }

    public async Task<IActionResult> Pdf(int id, CancellationToken cancellationToken)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return NotFound();
        }

        var bytes = await _reservations.GetPdfAsync(id, cancellationToken);
        return File(bytes, "application/pdf", $"Bon-{reservation.Code}.pdf");
    }

    public async Task<IActionResult> Qr(int id, CancellationToken cancellationToken)
    {
        var bytes = await _reservations.GetQrCodeAsync(id, cancellationToken);
        return File(bytes, "image/png");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _reservations.CancelAsync(id, cancellationToken);
        }
        catch (AppException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Mine));
    }

    private async Task<int?> GetClientIdAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        return user?.ClientId;
    }

    private async Task LoadRoomsAsync(CreateReservationViewModel model, CancellationToken cancellationToken)
    {
        model.Rooms = await _rooms.SearchAvailableAsync(model.CheckIn, model.CheckOut, model.Guests, cancellationToken);
    }
}
