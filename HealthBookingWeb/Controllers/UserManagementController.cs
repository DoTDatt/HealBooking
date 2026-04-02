using HealthBookingWeb.Data;
using HealthBookingWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthBookingWeb.Controllers
{
    public class UserManagementController : Controller
    {
        private readonly HealthBookingDbContext _context;

        public UserManagementController(HealthBookingDbContext context)
        {
            _context = context;
        }

        // ✅ Hiển thị danh sách người dùng
        public IActionResult Index()
        {
            var users = _context.Users.ToList();
            return View(users);
        }

        // ✅ Hiển thị form chỉnh quyền người dùng
        [HttpGet]
        public IActionResult EditRole(int id)
        {
            var user = _context.Users.Find(id);
            if (user == null) return NotFound();
            return View(user);
        }

        // ✅ Cập nhật quyền người dùng
        [HttpPost]
        public IActionResult EditRole(int id, string role)
        {
            var user = _context.Users.Find(id);
            if (user == null) return NotFound();

            user.Role = role;
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}
