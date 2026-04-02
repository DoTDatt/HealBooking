using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller
{
    private readonly HealthBookingDbContext _context;

    public AccountController(HealthBookingDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Login(string returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    public IActionResult Login(string email, string password)
    {
        var user = _context.Users.FirstOrDefault(u => u.Email == email && u.Password == password);

        if (user != null)
        {
            HttpContext.Session.SetString("UserId", user.UserId.ToString());
            HttpContext.Session.SetString("Role", user.Role);
            HttpContext.Session.SetString("FullName", user.FullName);
            return RedirectToAction("Index", "Home");
        }

        ViewBag.Error = "Đăng nhập thất bại. Vui lòng kiểm tra lại.";
        return View();
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index","Home");
    }


    [HttpGet]
    public IActionResult Register() => View();
    [HttpPost]
    public IActionResult Register(User newUser)
    {
        var exists = _context.Users.Any(u => u.Email == newUser.Email);
        if (exists)
        {
            ViewBag.Error = "Email đã tồn tại!";
            return View(newUser);
        }

        newUser.Role = "User"; // 👈 GÁN MẶC ĐỊNH ROLE TẠI ĐÂY
        _context.Users.Add(newUser);
        _context.SaveChanges();

        HttpContext.Session.SetString("UserId", newUser.UserId.ToString());
        HttpContext.Session.SetString("FullName", newUser.FullName);
        HttpContext.Session.SetString("Role", newUser.Role);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult TaoTaiKhoanBacSi()
    {
        return View();
    }
    [HttpPost]
    public IActionResult TaoTaiKhoanBacSi(User newUser)
    {
        if (_context.Users.Any(u => u.Email == newUser.Email))
        {
            ViewBag.Error = "Email đã tồn tại!";
            return View(newUser);
        }

        newUser.Role = "Doctor";
        _context.Users.Add(newUser);
        _context.SaveChanges();

        // Chuyển hướng tới form nhập hồ sơ bác sĩ
        return RedirectToAction("NhapThongTinBacSi", "Doctor", new { userId = newUser.UserId });
    }

}
