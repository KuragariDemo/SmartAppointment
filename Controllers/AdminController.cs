using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAppointment.Data;
using SmartAppointment.Models;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _db = db;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // ── Dashboard ──────────────────────────────────────────────────────
        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;

            var customers = await _userManager.GetUsersInRoleAsync("Customer");
            var staff = await _userManager.GetUsersInRoleAsync("Staff");

            var todayAppts = await _db.Appointments
                .Where(a => a.AppointmentDate.Date == today)
                .ToListAsync();

            var recentAppts = await _db.Appointments
                .Include(a => a.Customer)
                .Include(a => a.Service)
                .OrderByDescending(a => a.CreatedAt)
                .Take(8)
                .ToListAsync();

            // Weekly chart data (last 7 days)
            var weekly = new List<ChartDataPoint>();
            for (int i = 6; i >= 0; i--)
            {
                var d = today.AddDays(-i);
                var count = await _db.Appointments.CountAsync(a => a.AppointmentDate.Date == d);
                weekly.Add(new ChartDataPoint { Label = d.ToString("ddd"), Value = count });
            }

            // Status distribution
            var statusDist = new List<ChartDataPoint>
            {
                new() { Label = "Confirmed",  Value = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Confirmed),  Color = "#22c55e" },
                new() { Label = "Pending",    Value = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),    Color = "#f59e0b" },
                new() { Label = "Completed",  Value = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed),  Color = "#3b82f6" },
                new() { Label = "Cancelled",  Value = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Cancelled),  Color = "#ef4444" },
            };

            var vm = new AdminDashboardViewModel
            {
                TotalCustomers = customers.Count,
                TotalStaff = staff.Count,
                TotalUsers = await _userManager.Users.CountAsync(),
                TodayAppointments = todayAppts.Count,
                PendingAppointments = todayAppts.Count(a => a.Status == AppointmentStatus.Pending),
                CompletedToday = todayAppts.Count(a => a.Status == AppointmentStatus.Completed),
                ActiveQueueCount = await _db.Queues.CountAsync(q =>
                    q.GeneratedAt.Date == today && q.Status == QueueStatus.Waiting),
                TodayRevenue = await _db.Appointments
                    .Include(a => a.Service)
                    .Where(a => a.AppointmentDate.Date == today && a.Status == AppointmentStatus.Completed)
                    .SumAsync(a => (decimal?)a.Service.Price) ?? 0,
                RecentAppointments = recentAppts,
                WeeklyAppointments = weekly,
                StatusDistribution = statusDist
            };

            return View(vm);
        }

        // ── User Management ────────────────────────────────────────────────

        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.ToListAsync();
            var result = new List<(ApplicationUser User, IList<string> Roles)>();
            foreach (var u in users)
                result.Add((u, await _userManager.GetRolesAsync(u)));
            ViewBag.UserRoles = result;
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserActive(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();
            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = $"User {(user.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction("Users");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();
            var current = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, current);
            await _userManager.AddToRoleAsync(user, newRole);
            TempData["Success"] = $"Role changed to {newRole}.";
            return RedirectToAction("Users");
        }

        // ── Service Management ─────────────────────────────────────────────

        public async Task<IActionResult> Services()
        {
            var services = await _db.Services.OrderByDescending(s => s.CreatedAt).ToListAsync();
            return View(services);
        }

        [HttpGet]
        public IActionResult CreateService() => View(new Service());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateService(Service model)
        {
            if (!ModelState.IsValid) return View(model);
            model.CreatedAt = DateTime.Now;
            _db.Services.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Service created.";
            return RedirectToAction("Services");
        }

        [HttpGet]
        public async Task<IActionResult> EditService(int id)
        {
            var svc = await _db.Services.FindAsync(id);
            return svc == null ? NotFound() : View(svc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditService(Service model)
        {
            if (!ModelState.IsValid) return View(model);
            _db.Services.Update(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Service updated.";
            return RedirectToAction("Services");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteService(int id)
        {
            var svc = await _db.Services.FindAsync(id);
            if (svc != null) { _db.Services.Remove(svc); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Service deleted.";
            return RedirectToAction("Services");
        }

        // ── Appointment Management ─────────────────────────────────────────

        public async Task<IActionResult> Appointments(string? status, string? date)
        {
            var query = _db.Appointments
                .Include(a => a.Customer)
                .Include(a => a.Service)
                .Include(a => a.Staff).ThenInclude(s => s!.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<AppointmentStatus>(status, out var s))
                query = query.Where(a => a.Status == s);

            if (DateTime.TryParse(date, out var d))
                query = query.Where(a => a.AppointmentDate.Date == d.Date);

            var appointments = await query.OrderByDescending(a => a.AppointmentDate).ToListAsync();
            ViewBag.StatusFilter = status;
            ViewBag.DateFilter = date;
            return View(appointments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAppointmentStatus(int id, AppointmentStatus newStatus)
        {
            var appt = await _db.Appointments.FindAsync(id);
            if (appt == null) return NotFound();
            appt.Status = newStatus;
            appt.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Appointment status updated.";
            return RedirectToAction("Appointments");
        }

        // ── Staff Management ───────────────────────────────────────────────

        public async Task<IActionResult> StaffList()
        {
            var staffList = await _db.Staff
                .Include(s => s.User)
                .ToListAsync();
            return View(staffList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStaffAvailability(int staffId)
        {
            var staff = await _db.Staff.FindAsync(staffId);
            if (staff == null) return NotFound();
            staff.IsAvailable = !staff.IsAvailable;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Staff availability updated.";
            return RedirectToAction("StaffList");
        }
    }
}
