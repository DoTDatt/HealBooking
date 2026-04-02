using Microsoft.AspNetCore.Mvc;
using HealthBookingWeb.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthBookingWeb.Controllers;

public class MedicalFacilityController : Controller
{
    private readonly HealthBookingDbContext _context;

    public MedicalFacilityController(HealthBookingDbContext context)
    {
        _context = context;
    }

    // Hiển thị danh sách bệnh viện
    public IActionResult Index()
    {
        var facilities = _context.MedicalFacilities.ToList();
        return View(facilities);
    }

    public IActionResult Details(int id)
    {
        var facility = _context.MedicalFacilities
            .Include(f => f.DoctorProfiles)
                .ThenInclude(d => d.User)
            .Include(f => f.DoctorProfiles)
                .ThenInclude(d => d.Specialty)
            .FirstOrDefault(f => f.MedicalFacilityId == id);

        if (facility == null) return NotFound();

        return View(facility);
    }


}
