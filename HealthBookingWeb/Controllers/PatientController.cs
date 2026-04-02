using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;

namespace HealthBookingWeb.Controllers
{
    public class PatientProfileController : Controller
    {
        private readonly HealthBookingDbContext _context;

        public PatientProfileController(HealthBookingDbContext context)
        {
            _context = context;
        }

        // Bệnh nhân tạo hồ sơ
        [HttpGet]
        public IActionResult Create()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            // Kiểm tra nếu đã có hồ sơ thì chuyển sang Details
            var existingProfile = _context.PatientProfiles
                                          .FirstOrDefault(p => p.UserId == int.Parse(userId));
            if (existingProfile != null)
            {
                return RedirectToAction("Details");
            }

            return View();
        }

        [HttpPost]
        public IActionResult Create(PatientProfile profile)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            profile.UserId = int.Parse(userId);
            _context.PatientProfiles.Add(profile);
            _context.SaveChanges();

            return RedirectToAction("Details");
        }

       public IActionResult Details()
{
    var userId = HttpContext.Session.GetString("UserId");
    if (userId == null) return RedirectToAction("Login", "Account");

    var profile = _context.PatientProfiles
                          .Include(p => p.User)
                          .FirstOrDefault(p => p.UserId == int.Parse(userId));

    if (profile == null)
    {
        return RedirectToAction("Create");
    }

            // Lấy danh sách bệnh án của bệnh nhân
            var medicalRecords = _context.MedicalRecords
                                     .Where(m => m.PatientId == profile.PatientProfileId)
                                     .Select(m => new {
                                         m.MedicalRecordId,
                                         m.CreatedAt,
                                         m.Diagnosis,
                                         
                                         // Chỉ lấy các field cần thiết
                                     })
                                     .OrderByDescending(m => m.CreatedAt)
                                     .ToList();

            ViewBag.MedicalRecords = medicalRecords;

    return View(profile);
}

        // Bác sĩ hoặc admin xem danh sách toàn bộ hồ sơ
        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "Admin" && role != "Doctor")
                return Unauthorized(); // không có quyền

            var allProfiles = _context.PatientProfiles
                                      .Include(p => p.User)
                                      .ToList();

            return View(allProfiles);
        }

        // Bác sĩ chỉnh sửa hồ sơ bệnh nhân

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "Admin" && role != "Doctor")
                return Unauthorized();

            var profile = _context.PatientProfiles
                                  .Include(p => p.User) 
                                  .FirstOrDefault(p => p.PatientProfileId == id);

            if (profile == null) return NotFound();

            return View(profile);
        }



        [HttpPost]
        public IActionResult Edit(PatientProfile updatedProfile)
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "Admin" && role != "Doctor")
                return Unauthorized();

            var existingProfile = _context.PatientProfiles
                                          .FirstOrDefault(p => p.PatientProfileId == updatedProfile.PatientProfileId);

            if (existingProfile == null)
                return NotFound();

            // Cập nhật từng trường nếu có giá trị mới
            if (!string.IsNullOrEmpty(updatedProfile.Gender))
                existingProfile.Gender = updatedProfile.Gender;

            if (updatedProfile.DateOfBirth != default)
                existingProfile.DateOfBirth = updatedProfile.DateOfBirth;

            if (!string.IsNullOrEmpty(updatedProfile.Address))
                existingProfile.Address = updatedProfile.Address;

            if (!string.IsNullOrEmpty(updatedProfile.PhoneNumber))
                existingProfile.PhoneNumber = updatedProfile.PhoneNumber;

            if (!string.IsNullOrEmpty(updatedProfile.MedicalHistory))
                existingProfile.MedicalHistory = updatedProfile.MedicalHistory;

            _context.SaveChanges();

            return RedirectToAction("Index");
        }





        public IActionResult Dashboard(string search)
        {
            var role = HttpContext.Session.GetString("Role");
            if (role != "Admin" && role != "Doctor")
                return Unauthorized();

            var profiles = _context.PatientProfiles
                                    .Include(p => p.User)
                                    .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                profiles = profiles.Where(p => p.User.FullName.Contains(search));
            }

            return View(profiles.ToList());
        }



    }
}