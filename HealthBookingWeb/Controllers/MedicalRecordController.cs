using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthBookingWeb.Controllers
{
    public class MedicalRecordController : Controller
    {
        private readonly HealthBookingDbContext _context;

        public MedicalRecordController(HealthBookingDbContext context)
        {
            _context = context;
        }

        // GET: /MedicalRecord/Index - Hiển thị danh sách bệnh án
        public async Task<IActionResult> Index(string search)
        {
            var records = _context.MedicalRecords
                .Include(r => r.Booking)
                    .ThenInclude(b => b.Schedule)
                        .ThenInclude(s => s.Doctor)
                .Include(r => r.Patient)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                records = records.Where(r =>
                    r.Patient.Email.Contains(search) ||
                    r.Patient.FullName.Contains(search));
            }

            return View(await records.OrderByDescending(r => r.CreatedAt).ToListAsync());
        }

        // GET: /MedicalRecord/Create?bookingId=5
        public async Task<IActionResult> Create(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Doctor)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return NotFound();

            ViewBag.Booking = booking;

            var model = new MedicalRecord
            {
                BookingId = booking.BookingId,
                PatientId = booking.UserId,
                Diagnosis = "",
                Symptoms = "",
                TreatmentPlan = "",
                Medicines = "",
                Notes = ""
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicalRecord medicalRecord)
        {
            try
            {
                // Loại bỏ validation cho navigation properties
                ModelState.Remove("Booking");
                ModelState.Remove("Patient");

                // Kiểm tra xem booking có tồn tại không
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Schedule)
                        .ThenInclude(s => s.Doctor)
                    .FirstOrDefaultAsync(b => b.BookingId == medicalRecord.BookingId);

                if (booking == null)
                {
                    ModelState.AddModelError("", "Không tìm thấy lịch khám.");
                    ViewBag.Booking = booking;
                    return View(medicalRecord);
                }

                // Kiểm tra xem patient có tồn tại không
                var patient = await _context.Users.FindAsync(medicalRecord.PatientId);
                if (patient == null)
                {
                    ModelState.AddModelError("", "Không tìm thấy thông tin bệnh nhân.");
                    ViewBag.Booking = booking;
                    return View(medicalRecord);
                }

                // Kiểm tra xem đã có bệnh án cho booking này chưa
                var existingRecord = await _context.MedicalRecords
                    .FirstOrDefaultAsync(r => r.BookingId == medicalRecord.BookingId);

                if (existingRecord != null)
                {
                    ModelState.AddModelError("", "Lịch khám này đã có bệnh án.");
                    ViewBag.Booking = booking;
                    return View(medicalRecord);
                }

                // Validate dữ liệu bắt buộc
                if (string.IsNullOrWhiteSpace(medicalRecord.Diagnosis))
                {
                    ModelState.AddModelError("Diagnosis", "Vui lòng nhập chẩn đoán");
                }

                if (string.IsNullOrWhiteSpace(medicalRecord.Medicines))
                {
                    ModelState.AddModelError("Medicines", "Vui lòng nhập thuốc và liều dùng");
                }

                if (medicalRecord.BookingId <= 0)
                {
                    ModelState.AddModelError("BookingId", "BookingId không hợp lệ");
                }

                if (medicalRecord.PatientId <= 0)
                {
                    ModelState.AddModelError("PatientId", "PatientId không hợp lệ");
                }

                if (ModelState.IsValid)
                {
                    // Tạo medical record mới
                    var newRecord = new MedicalRecord
                    {
                        BookingId = medicalRecord.BookingId,
                        PatientId = medicalRecord.PatientId,
                        Diagnosis = medicalRecord.Diagnosis.Trim(),
                        Symptoms = medicalRecord.Symptoms?.Trim() ?? "",
                        TreatmentPlan = medicalRecord.TreatmentPlan?.Trim() ?? "",
                        Medicines = medicalRecord.Medicines.Trim(),
                        Notes = medicalRecord.Notes?.Trim() ?? "",
                        CreatedAt = DateTime.Now
                    };

                    _context.MedicalRecords.Add(newRecord);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Đã lưu bệnh án thành công!";
                    return RedirectToAction("Index");
                }

                // Nếu có lỗi, load lại thông tin booking
                ViewBag.Booking = booking;
                return View(medicalRecord);
            }
            catch (Exception ex)
            {
                // Log lỗi nếu cần
                Console.WriteLine($"❌ Lỗi khi lưu bệnh án: {ex.Message}");
                Console.WriteLine($"❌ Chi tiết lỗi: {ex.InnerException?.Message}");
                ModelState.AddModelError("", "Có lỗi xảy ra khi lưu bệnh án. Vui lòng thử lại.");

                // Load lại thông tin booking
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Schedule)
                        .ThenInclude(s => s.Doctor)
                    .FirstOrDefaultAsync(b => b.BookingId == medicalRecord.BookingId);

                ViewBag.Booking = booking;
                return View(medicalRecord);
            }
        }

        // Chọn booking để tạo bệnh án
        public async Task<IActionResult> ChooseBooking(string search, DateTime? fromDate, DateTime? toDate)
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // Lấy danh sách Booking chưa có bệnh án
            var recordedBookingIds = await _context.MedicalRecords
                .Select(r => r.BookingId)
                .ToListAsync();

            var bookings = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Doctor)
                        .ThenInclude(d => d.User)
                .Where(b =>
                    !recordedBookingIds.Contains(b.BookingId) &&
                    b.Schedule.Doctor.UserId == userId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                bookings = bookings.Where(b =>
                    b.User.FullName.Contains(search) || b.User.Email.Contains(search));
            }

            if (fromDate.HasValue)
            {
                bookings = bookings.Where(b => b.BookingDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                bookings = bookings.Where(b => b.BookingDate <= toDate.Value);
            }

            return View(await bookings.OrderByDescending(b => b.BookingDate).ToListAsync());
        }

        // Xem bệnh án của bệnh nhân
        public async Task<IActionResult> MyMedicalRecords()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var records = await _context.MedicalRecords
                .Where(r => r.PatientId == userId)
                .Include(r => r.Booking)
                    .ThenInclude(b => b.Schedule)
                        .ThenInclude(s => s.Doctor)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(records);
        }

        // Xem chi tiết bệnh án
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
                                     .Where(m => m.PatientId == profile.UserId)
                                     .Include(m => m.Booking)
                                         .ThenInclude(b => b.Schedule)
                                             .ThenInclude(s => s.Doctor)
                                     .OrderByDescending(m => m.CreatedAt)
                                     .ToList();

            ViewBag.MedicalRecords = medicalRecords;
            return View(profile);
        }

        // Chọn bệnh nhân để xem bệnh án
        public async Task<IActionResult> SelectPatient()
        {
            var patients = await _context.PatientProfiles
                .Include(p => p.User)
                .OrderBy(p => p.User.FullName)
                .ToListAsync();

            return View(patients);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var profile = await _context.PatientProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == id);

            if (profile == null) return NotFound();

            return View(profile);
        }

        // POST: PatientProfile/Edit/5
        // POST: PatientProfile/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, IFormCollection form)
        {
            var profile = await _context.PatientProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == id);

            if (profile == null)
                return NotFound();

            try
            {
                // Cập nhật thủ công từ form
                profile.Gender = form["Gender"];
                profile.PhoneNumber = form["PhoneNumber"];
                profile.DateOfBirth = DateTime.Parse(form["DateOfBirth"]);

                // Cập nhật thông tin User liên kết
                profile.User.FullName = form["User.FullName"];
                profile.User.Email = form["User.Email"];

                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật hồ sơ bệnh nhân thành công!";
                return RedirectToAction("SelectPatient", "MedicalRecord");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật: " + ex.Message);
                return View(profile);
            }
        }


        // Xem bệnh án theo bệnh nhân
        public async Task<IActionResult> PatientRecords(int userId)
        {
            var records = await _context.MedicalRecords
                .Include(r => r.Booking)
                    .ThenInclude(b => b.Schedule)
                        .ThenInclude(s => s.Doctor)
                .Include(r => r.Patient)
                .Where(r => r.PatientId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.Patient = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            return View(records);
        }
        // Thêm action này vào MedicalRecordController của bạn

        [HttpGet]
        public async Task<IActionResult> GetMedicalRecordForPrint(int id)
        {
            try
            {
                var medicalRecord = await _context.MedicalRecords
                    .Include(m => m.Patient)
                    .Include(m => m.Booking)
                        .ThenInclude(b => b.Schedule)
                        .ThenInclude(s => s.Doctor)
                    .FirstOrDefaultAsync(m => m.MedicalRecordId == id);

                if (medicalRecord == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy bệnh án" });
                }

                // Tạo object chứa thông tin cần thiết cho việc in
                var printData = new
                {
                    success = true,
                    medicalRecord = new
                    {
                        medicalRecordId = medicalRecord.MedicalRecordId,
                        diagnosis = medicalRecord.Diagnosis,
                        symptoms = medicalRecord.Symptoms,
                        treatmentPlan = medicalRecord.TreatmentPlan,
                        medicines = medicalRecord.Medicines,
                        notes = medicalRecord.Notes,
                        createdAt = medicalRecord.CreatedAt,
                        patient = new
                        {
                            fullName = medicalRecord.Patient.FullName,
                            email = medicalRecord.Patient.Email,
                            
                        },
                        booking = new
                        {
                            bookingDate = medicalRecord.Booking.BookingDate,
                            schedule = new
                            {
                                timeSlot = medicalRecord.Booking.Schedule.TimeSlot,
                                doctor = new
                                {
                                    
                                    specialty = medicalRecord.Booking.Schedule.Doctor.Specialty
                                }
                            }
                        }
                    }
                };

                return Json(printData);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }
    }
}