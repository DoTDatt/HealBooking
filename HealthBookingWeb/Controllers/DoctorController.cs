using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using System.Numerics;
using System.Net.Mail;
using System.Net;
using System;


namespace HealthBookingWeb.Controllers;

public class DoctorController : Controller
{
    private readonly HealthBookingDbContext _context;
    private readonly IVnPayService _vnpayService;
    public DoctorController(HealthBookingDbContext context, IVnPayService vnpayService)
    {
        _context = context;
        _vnpayService = vnpayService;
    }

    // Danh sách bác sĩ
    public IActionResult DanhSachBacSi()
    {
        var doctors = _context.DoctorProfiles
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .ToList();

        return View(doctors);
    }

    // Hồ sơ chi tiết bác sĩ
    public IActionResult ChiTietBacSi(int id)
    {
        var doctor = _context.DoctorProfiles
            .Include(d => d.Specialty)
            .Include(d => d.User)
            .FirstOrDefault(d => d.DoctorProfileId == id);  

        if (doctor == null) return NotFound();

        return View(doctor);
    }

    [HttpGet]
    public IActionResult NhapThongTinBacSi(int userId)
    {
        var role = HttpContext.Session.GetString("Role");
        if (role != "Admin")
            return RedirectToAction("AccessDenied", "Account");

        var model = new DoctorProfile { UserId = userId };
        return View(model);
    }




    [HttpPost]
    public IActionResult NhapThongTinBacSi(DoctorProfile profile)
    {
        if (!ModelState.IsValid)
        {
            // Hiển thị lỗi nếu có
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            foreach (var err in errors)
            {
                Console.WriteLine("❌ " + err); // bạn có thể log ra file, hoặc hiển thị ra ViewBag nếu cần
            }
            return View(profile);
        }

        try
        {
            _context.DoctorProfiles.Add(profile);
            var affected = _context.SaveChanges();
            Console.WriteLine($"✅ Hồ sơ đã lưu: {affected} record(s)");
            return RedirectToAction("DanhSachBacSi");
        }
        catch (Exception ex)
        {
            Console.WriteLine("❌ Lỗi khi lưu hồ sơ bác sĩ: " + ex.Message);
            ViewBag.Error = "Đã xảy ra lỗi khi lưu. Vui lòng kiểm tra lại.";
            return View(profile);
        }
    }


    [HttpGet]
    public IActionResult Book(int doctorId, DateTime? date)
    {
        var doctor = _context.DoctorProfiles
            .Include(d => d.Specialty)
            .Include(d => d.User)
            .Include(d => d.MedicalFacility)
            .FirstOrDefault(d => d.DoctorProfileId == doctorId);

        if (doctor == null) return NotFound();

        var allSchedules = _context.Schedules
            .Where(s => s.DoctorId == doctorId && s.Date >= DateTime.Today)
            .OrderBy(s => s.Date)
            .ToList();

        if (date.HasValue)
        {
            allSchedules = allSchedules
                .Where(s => s.Date.Date == date.Value.Date)
                .ToList();
        }

        // Đếm số lượt đã đặt mỗi ScheduleId
        var bookingCounts = _context.Bookings
            .Where(b => allSchedules.Select(s => s.ScheduleId).Contains(b.ScheduleId))
            .GroupBy(b => b.ScheduleId)
            .ToDictionary(g => g.Key, g => g.Count());

        ViewBag.BookingCounts = bookingCounts;
        ViewBag.Schedules = allSchedules;
        ViewBag.Doctor = doctor;
        ViewBag.DoctorId = doctorId;
        ViewBag.SelectedDate = date?.ToString("yyyy-MM-dd");

        return View();
    }

    [HttpPost]
    public IActionResult Book(int scheduleId, string appointmentType)
    {
        var sessionUserId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(sessionUserId))
        {
            var currentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;
            return RedirectToAction("Login", "Account", new { returnUrl = currentUrl });
        }

        int userId = int.Parse(sessionUserId);

        var schedule = _context.Schedules.FirstOrDefault(s => s.ScheduleId == scheduleId);
        if (schedule == null)
        {
            TempData["Error"] = "Khung giờ không tồn tại.";
            return RedirectToAction("Book", new { doctorId = schedule?.DoctorId });
        }

        // Đếm số người đã đặt trong khung giờ
        var currentCount = _context.Bookings.Count(b => b.ScheduleId == scheduleId);
        if (currentCount >= 3)
        {
            TempData["Error"] = "Khung giờ này đã đủ 3 bệnh nhân.";
            return RedirectToAction("Book", new { doctorId = schedule.DoctorId });
        }

        // Lưu tạm dữ liệu trong TempData để truyền sang trang xác nhận
        TempData["ScheduleId"] = scheduleId;
        TempData["AppointmentType"] = appointmentType;
        TempData["UserId"] = userId;

        return RedirectToAction("XacNhanThanhToan");
    }


    public IActionResult XacNhanThanhToan()
    {
        int scheduleId = int.Parse(TempData["ScheduleId"].ToString());
        string appointmentType = TempData["AppointmentType"].ToString();
        int userId = int.Parse(TempData["UserId"].ToString());

        var schedule = _context.Schedules
            .Include(s => s.Doctor)
            .ThenInclude(d => d.User)
            .FirstOrDefault(s => s.ScheduleId == scheduleId);

        var user = _context.Users.Find(userId);

        ViewBag.Schedule = schedule;
        ViewBag.User = user;
        ViewBag.AppointmentType = appointmentType;


        return View();
    }


    [HttpPost]
    public IActionResult ThanhToan(int scheduleId, string appointmentType, string paymentMethod)
    {
        var userId = int.Parse(HttpContext.Session.GetString("UserId"));

        if (paymentMethod == "Cash")
        {

            var schedule = _context.Schedules
         .Include(s => s.Doctor)
         .ThenInclude(d => d.User)
         .FirstOrDefault(s => s.ScheduleId == scheduleId);

           var booking = new Booking
{
    UserId = userId,
    ScheduleId = scheduleId,
    AppointmentType = appointmentType,
    BookingDate = DateTime.Now
};

_context.Bookings.Add(booking);
_context.SaveChanges(); // để lấy booking.BookingId

// 👉 Tạo Payment sau khi có BookingId
var payment = new Payment
{
    BookingId = booking.BookingId,
    Method = paymentMethod,
    IsPaid = paymentMethod == "Cash" ? false : true // tuỳ tình huống
};

_context.Payments.Add(payment);
_context.Schedules.Find(scheduleId)!.IsBooked = true;
_context.SaveChanges();
            // Gửi email xác nhận đặt lịch khám trực tiếp
            var user = _context.Users.Find(userId);
            string body = $@"
    <h3>Đặt lịch khám thành công</h3>
    <p>Xin chào {user.FullName},</p>
    <p>Bạn đã đặt lịch khám trực tiếp với bác sĩ <strong>{schedule.Doctor.User.FullName}</strong>.</p>
    <p><strong>Ngày khám:</strong> {schedule.Date:dd/MM/yyyy}</p>
    <p><strong>Giờ:</strong> {schedule.TimeSlot}</p>
    <p>Hình thức thanh toán: <strong>Tiền mặt</strong> khi đến khám.</p>
    <p>Cảm ơn bạn đã sử dụng dịch vụ!</p>
";
            SendConfirmationEmail("panhhuni@gmail.com", "Xác nhận đặt lịch khám trực tiếp", body);


            // Gửi TempData để hiển thị ở trang xác nhận
            TempData["DoctorName"] = schedule.Doctor.User.FullName;
            TempData["Date"] = schedule.Date.ToString("dd/MM/yyyy");
            TempData["Time"] = schedule.TimeSlot;

            return RedirectToAction("ThanhToanThanhCong");
        }
        else if (paymentMethod == "VNPAY")
        {
            var schedule = _context.Schedules
                .Include(s => s.Doctor)
                .FirstOrDefault(s => s.ScheduleId == scheduleId);

            long amount = schedule.Doctor.ExaminationFee * 100;
            var model = new VNPayModel
            {
                TmnCode = "WJQFPC6Q",
                Amount = amount,
                TxnRef = Guid.NewGuid().ToString("N").Substring(0, 10),
                OrderInfo = $"Lịch khám của user {userId}, schedule {scheduleId}",
                OrderType = "health",
                ReturnUrl = $"https://localhost:7251/VNPay/PaymentReturn?userId={userId}&scheduleId={scheduleId}&type={appointmentType}",

                CreateDate = DateTime.Now.ToString("yyyyMMddHHmmss"),
                IpAddr = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1"
            };

            var redirectUrl = _vnpayService.CreatePaymentUrl(model);
            return Redirect(redirectUrl);
        }
        return BadRequest();
    }


    public IActionResult ThanhToanThanhCong()
    {
        return View();
    }

    private void SendConfirmationEmail(string toEmail, string subject, string body)
    {
        var fromEmail = "panhhuni@gmail.com";
        var appPassword = "nyrb bbct alyv nton";

        using var client = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(fromEmail, appPassword)
        };

        var mail = new MailMessage(fromEmail, toEmail, subject, body)
        {
            IsBodyHtml = true
        };

        client.Send(mail);
    }

    public IActionResult LichKham()
    {
        var userIdStr = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Account");

        int userId = int.Parse(userIdStr);

        // Tìm DoctorProfile tương ứng với User đang đăng nhập
        var doctorProfile = _context.DoctorProfiles.FirstOrDefault(d => d.UserId == userId);
        if (doctorProfile == null) return NotFound("Không tìm thấy hồ sơ bác sĩ.");

        int doctorId = doctorProfile.DoctorProfileId;

        // Lấy danh sách lịch khám của bác sĩ
        var bookings = _context.Bookings
            .Include(b => b.User)
            .Include(b => b.Schedule)
            .Where(b => b.Schedule.DoctorId == doctorId)
            .OrderBy(b => b.Schedule.Date)
            .ToList();

        return View(bookings);
    }

}


