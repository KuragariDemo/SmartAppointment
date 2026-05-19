using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAppointment.Data;
using SmartAppointment.Models;
using SmartAppointment.Services;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Controllers
{
    [Authorize(Roles = "Staff,Admin")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IQueueService _queueService;

        public StaffController(ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            IQueueService queueService)
        {
            _db = db;
            _userManager = userManager;
            _queueService = queueService;
        }

        // ── Staff Dashboard ────────────────────────────────────────────────
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            var staffProfile = await _db.Staff.FirstOrDefaultAsync(s => s.UserId == user!.Id);

            var today = DateTime.Today;

            // If Admin is viewing, show all; if Staff, show only their appointments
            var query = _db.Appointments
                .Include(a => a.Customer)
                .Include(a => a.Service)
                .Include(a => a.Queue)
                .Where(a => a.AppointmentDate.Date == today);

            if (User.IsInRole("Staff") && staffProfile != null)
                query = query.Where(a => a.StaffId == staffProfile.Id);

            var todayAppts = await query.OrderBy(a => a.AppointmentTime).ToListAsync();
            var activeQueue = await _queueService.GetTodayActiveQueueAsync();

            var vm = new StaffDashboardViewModel
            {
                StaffName = user?.FullName ?? "Staff",
                TodayTotal = todayAppts.Count,
                Completed = todayAppts.Count(a => a.Status == AppointmentStatus.Completed),
                Waiting = todayAppts.Count(a => a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Pending),
                TodayAppointments = todayAppts,
                ActiveQueue = activeQueue
            };

            return View(vm);
        }

        // ── Queue Control Panel ────────────────────────────────────────────
        public async Task<IActionResult> QueuePanel()
        {
            var queue = await _queueService.GetTodayActiveQueueAsync();
            var current = await _queueService.GetCurrentServingAsync();
            ViewBag.CurrentServing = current;
            return View(queue);
        }

        // ── AJAX: Call Next in Queue ───────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CallNext()
        {
            var next = await _db.Queues
                .Include(q => q.Appointment).ThenInclude(a => a.Customer)
                .Where(q => q.Status == QueueStatus.Waiting && q.GeneratedAt.Date == DateTime.Today)
                .OrderBy(q => q.QueueNumber)
                .FirstOrDefaultAsync();

            if (next == null) return Json(new { success = false, message = "No more customers in queue." });

            // Mark previous Serving as Done
            var serving = await _db.Queues
                .FirstOrDefaultAsync(q => q.Status == QueueStatus.Serving && q.GeneratedAt.Date == DateTime.Today);
            if (serving != null)
            {
                serving.Status = QueueStatus.Done;
                serving.CompletedAt = DateTime.Now;
                var prevAppt = await _db.Appointments.FindAsync(serving.AppointmentId);
                if (prevAppt != null) prevAppt.Status = AppointmentStatus.Completed;
            }

            next.Status = QueueStatus.Called;
            next.CalledAt = DateTime.Now;
            await _db.SaveChangesAsync();

            return Json(new
            {
                success = true,
                queueNumber = next.QueueNumber,
                customerName = next.Appointment?.Customer?.FullName ?? "-"
            });
        }

        // ── AJAX: Mark as Serving ──────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartServing(int queueId)
        {
            var success = await _queueService.UpdateQueueStatusAsync(queueId, QueueStatus.Serving);
            return Json(new { success });
        }

        // ── AJAX: Mark as Done ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkDone(int queueId)
        {
            var success = await _queueService.UpdateQueueStatusAsync(queueId, QueueStatus.Done);
            return Json(new { success });
        }

        // ── AJAX: Skip ─────────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Skip(int queueId)
        {
            var success = await _queueService.UpdateQueueStatusAsync(queueId, QueueStatus.Skipped);
            return Json(new { success });
        }

        // ── Update Appointment Staff Notes ─────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStaffNotes(int appointmentId, string notes)
        {
            var appt = await _db.Appointments.FindAsync(appointmentId);
            if (appt == null) return NotFound();
            appt.StaffNotes = notes;
            appt.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Notes saved.";
            return RedirectToAction("Dashboard");
        }
    }
}
