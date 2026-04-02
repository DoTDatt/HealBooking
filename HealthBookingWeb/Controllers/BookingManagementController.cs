using HealthBookingWeb.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class BookingController : Controller
{
    private readonly HealthBookingDbContext _context;

    public BookingController(HealthBookingDbContext context)
    {
        _context = context;
    }

    // Admin xem tất cả lịch đặt
    public IActionResult TatCaLichDat(int? doctorId, int? facilityId, DateTime? fromDate, DateTime? toDate)
    {
        var bookings = _context.Bookings
            .Include(b => b.User)
            .Include(b => b.Schedule)
                .ThenInclude(s => s.Doctor)
                    .ThenInclude(d => d.User)
            .Include(b => b.Schedule.Doctor.Specialty)
            .Include(b => b.Schedule.Doctor.MedicalFacility)
            .AsQueryable();

        // Lọc theo bác sĩ được chọn
        if (doctorId.HasValue)
        {
            bookings = bookings.Where(b => b.Schedule.Doctor.DoctorProfileId == doctorId.Value);
        }

        if (facilityId.HasValue)
        {
            bookings = bookings.Where(b => b.Schedule.Doctor.MedicalFacilityId == facilityId.Value);
        }

        if (fromDate.HasValue)
        {
            bookings = bookings.Where(b => b.Schedule.Date >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            bookings = bookings.Where(b => b.Schedule.Date <= toDate.Value);
        }

        // Lấy danh sách cơ sở y tế
        var facilities = _context.MedicalFacilities.ToList();
        ViewBag.Facilities = facilities;

        // Lấy danh sách bác sĩ
        var doctors = _context.DoctorProfiles
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .Include(d => d.MedicalFacility)
            .OrderBy(d => d.User.FullName)
            .ToList();
        ViewBag.Doctors = doctors;

        return View(bookings.OrderByDescending(b => b.Schedule.Date).ToList());
    }
}