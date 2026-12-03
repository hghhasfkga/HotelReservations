using System.Diagnostics;
using HotelReservation.Application.Interfaces;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly IRoomService _rooms;
    private readonly IDashboardService _dashboard;

    public HomeController(IRoomService rooms, IDashboardService dashboard)
    {
        _rooms = rooms;
        _dashboard = dashboard;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewBag.RoomTypes = await _rooms.GetActiveRoomTypesAsync(cancellationToken);
        ViewBag.AvailableRooms = (await _dashboard.GetAsync(cancellationToken)).AvailableRooms;
        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
