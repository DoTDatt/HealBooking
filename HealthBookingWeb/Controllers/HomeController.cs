using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using HealthBookingWeb.Models;
using Microsoft.EntityFrameworkCore;
using HealthBookingWeb.Data;

namespace HealthBookingWeb.Data;

public class HomeController : Controller
{
    private readonly HealthBookingDbContext _context;

    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger, HealthBookingDbContext context)
    {
        _logger = logger;
        _context = context;
    }


    public IActionResult Index()
    {
        return View();
    }

    public IActionResult LichDaDat()
    {
        var userIdStr = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Account");

        int userId = int.Parse(userIdStr);

        var bookings = _context.Bookings
            .Include(b => b.Schedule)
                .ThenInclude(s => s.Doctor).ThenInclude(d => d.User)
            .Include(b => b.Schedule)
                .ThenInclude(s => s.Doctor).ThenInclude(d => d.Specialty)
            .Include(b => b.Schedule)
                .ThenInclude(s => s.Doctor).ThenInclude(d => d.MedicalFacility)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookingDate)
            .ToList();

        return View(bookings);
    }


    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }


    


}
