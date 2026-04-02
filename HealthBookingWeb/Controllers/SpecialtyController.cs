using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace HealthBookingWeb.Controllers
{
    public class SpecialtyController : Controller
    {
        private readonly HealthBookingDbContext _context;
        public SpecialtyController(HealthBookingDbContext context) => _context = context;

        public IActionResult Index()
        {
            var specialties = _context.Specialties.ToList();
            return View(specialties);
        }

        public IActionResult ChiTiet(int id)
        {
            var chuyenKhoa = _context.Specialties
                .Include(s => s.DoctorProfiles)
                    .ThenInclude(d => d.User)
                .FirstOrDefault(s => s.SpecialtyId == id);

            if (chuyenKhoa == null) return NotFound();

            var doctors = _context.DoctorProfiles
                .Include(d => d.User)
                .Include(d => d.MedicalFacility)
                .Where(d => d.SpecialtyId == id)
                .ToList();

            ViewBag.Doctors = doctors;
            return View(chuyenKhoa);
        }
    }
}
