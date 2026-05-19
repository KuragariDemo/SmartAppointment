using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAppointment.Data;
using SmartAppointment.Models;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET: / — Public landing page
        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                // Redirect logged-in users to their role dashboard
                if (User.IsInRole("Admin"))  return RedirectToAction("Dashboard", "Admin");
                if (User.IsInRole("Staff"))  return RedirectToAction("Dashboard", "Staff");
                return RedirectToAction("Dashboard"); // Customer
            }

            ViewBag.Services = await _db.Services.Where(s => s.IsActive).ToListAsync();
            return View();
        }

        // GET: /Home/Dashboard — Customer dashboard
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index");

            var now = DateTime.Now;
            var upcoming = await _db.Appointments
                .Include(a => a.Service)
                .Include(a => a.Staff).ThenInclude(s => s!.User)
                .Where(a => a.CustomerId == user.Id
                         && a.AppointmentDate >= now.Date
                         && (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Pending))
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .Take(5)
                .ToListAsync();

            var todayAppt = upcoming.FirstOrDefault(a => a.AppointmentDate.Date == DateTime.Today);

            var queueStatus = todayAppt != null
                ? await _db.Queues
                    .Where(q => q.AppointmentId == todayAppt.Id)
                    .FirstOrDefaultAsync()
                : null;

            var vm = new CustomerDashboardViewModel
            {
                CustomerName = user.FullName,
                TotalBookings = await _db.Appointments.CountAsync(a => a.CustomerId == user.Id),
                UpcomingAppointments = upcoming.Count,
                CompletedAppointments = await _db.Appointments.CountAsync(a =>
                    a.CustomerId == user.Id && a.Status == AppointmentStatus.Completed),
                UpcomingList = upcoming,
                TodayAppointment = todayAppt,
                CurrentQueuePosition = queueStatus
            };

            return View(vm);
        }

        // GET: /Home/Privacy
        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View();
    }
}
