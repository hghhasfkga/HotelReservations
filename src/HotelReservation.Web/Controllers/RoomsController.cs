using HotelReservation.Application.Common;
using HotelReservation.Application.Interfaces;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

public sealed class RoomsController : Controller
{
    private readonly IRoomService _rooms;

    public RoomsController(IRoomService rooms)
    {
        _rooms = rooms;
    }

    public async Task<IActionResult> Index(PagedQuery query, CancellationToken cancellationToken)
    {
        return View(await _rooms.GetRoomTypesAsync(query, cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var roomType = await _rooms.GetRoomTypeAsync(id, cancellationToken);
        if (roomType is null)
        {
            return NotFound();
        }

        return View(roomType);
    }

    [HttpGet]
    public async Task<IActionResult> Availability(RoomSearchViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            model.Results = await _rooms.SearchAvailableAsync(model.CheckIn, model.CheckOut, model.Guests, cancellationToken);
        }

        return View(model);
    }
}
