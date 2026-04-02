using Microsoft.AspNetCore.Mvc;
using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web;

public class VNPayController : Controller
{
    private readonly HealthBookingDbContext _context;
    private readonly IVnPayService _vnpayService;

    public VNPayController(HealthBookingDbContext context, IVnPayService vnpayService)
    {
        _context = context;
        _vnpayService = vnpayService;
    }



    [HttpGet]
    public IActionResult RedirectToVnpay(int scheduleId,string appointmentType)
    {
        var schedule = _context.Schedules
            .Include(s => s.Doctor).ThenInclude(d => d.User)
            .FirstOrDefault(s => s.ScheduleId == scheduleId);

        if (schedule == null) return NotFound("Không tìm thấy lịch khám");
        int userId = int.Parse(HttpContext.Session.GetString("UserId") ?? "0");
        long amount = schedule.Doctor.ExaminationFee * 100;

        var model = new VNPayModel
        {
            TmnCode = "WJQFPC6Q",
            Amount = amount,
            TxnRef = Guid.NewGuid().ToString("N").Substring(0, 10),
            OrderInfo = $"Lịch khám user {userId} schedule {scheduleId}",
            ReturnUrl = $"https://localhost:7251/VNPay/PaymentReturn?userId={userId}&scheduleId={scheduleId}&type={appointmentType}",

            CreateDate = DateTime.Now.ToString("yyyyMMddHHmmss"),
            IpAddr = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1"
        };

        var url = _vnpayService.CreatePaymentUrl(model);
        return Redirect(url);
    }
    [HttpGet]
    public IActionResult PaymentReturn()
    {
        var query = HttpContext.Request.Query;

        if (!query.ContainsKey("vnp_ResponseCode") || !query.ContainsKey("vnp_OrderInfo"))
        {
            return RedirectToAction("Index", "Home");
        }

        string vnpResponseCode = query["vnp_ResponseCode"];
        if (vnpResponseCode != "00") return RedirectToAction("Index", "Home");

        int userId = int.Parse(query["userId"]);
        int scheduleId = int.Parse(query["scheduleId"]);
        string appointmentType = query["type"];

        var schedule = _context.Schedules
            .Include(s => s.Doctor)
            .ThenInclude(d => d.User)
            .FirstOrDefault(s => s.ScheduleId == scheduleId);

        var user = _context.Users.Find(userId);
        if (schedule == null || user == null) return RedirectToAction("Index", "Home");

        var booking = new Booking
        {
            UserId = userId,
            ScheduleId = scheduleId,
            AppointmentType = appointmentType,
            BookingDate = DateTime.Now
        };
        _context.Bookings.Add(booking);
        _context.SaveChanges();

        var payment = new Payment
        {
            BookingId = booking.BookingId,
            Method = "VNPAY",
            Amount = schedule.Doctor.ExaminationFee,
            IsPaid = true
        };

        _context.Payments.Add(payment);
        schedule.IsBooked = true;
        _context.SaveChanges();

        string body = $@"
        <h3>Đặt lịch khám thành công</h3>
        <p>Xin chào {user.FullName},</p>
        <p>Bạn đã thanh toán và đặt lịch khám <strong>{appointmentType}</strong> với bác sĩ <strong>{schedule.Doctor.User.FullName}</strong>.</p>
        <p><strong>Ngày khám:</strong> {schedule.Date:dd/MM/yyyy}</p>
        <p><strong>Giờ:</strong> {schedule.TimeSlot}</p>
        <p>Cảm ơn bạn đã sử dụng dịch vụ!</p>";

        SendConfirmationEmail(user.Email, "Xác nhận đặt lịch khám", body);

        TempData["Status"] = "success";
        TempData["Doctor"] = schedule.Doctor.User.FullName;
        TempData["Date"] = schedule.Date.ToString("dd/MM/yyyy");
        TempData["Time"] = schedule.TimeSlot;
        TempData["Method"] = "VNPAY";
        TempData["Amount"] = schedule.Doctor.ExaminationFee.ToString("N0") + " VND";

        return View("PaymentResult");
    }


    public IActionResult PaymentResult()
    {
        return View();
    }

    private void SendConfirmationEmail(string to, string subject, string body)
    {
        try
        {
            string from = "panhhuni@gmail.com";
            string pass = "nyrb bbct alyv nton";

            var smtp = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                Credentials = new NetworkCredential(from, pass),
                EnableSsl = true
            };

            var msg = new MailMessage(from, to, subject, body)
            {
                IsBodyHtml = true
            };

            smtp.Send(msg);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Mail error: {ex.Message}");
        }
    }

   
}
