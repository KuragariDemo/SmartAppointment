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
    [Authorize]
    public class AppointmentController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public AppointmentController(ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            IAppointmentService appointmentService)
        {
            _db = db;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        // ── GET: /Appointment/Book ──────────────────────────────────────────
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Book()
        {
            var services = await _db.Services.Where(s => s.IsActive).ToListAsync();
            var staff = await _db.Staff
                .Include(s => s.User)
                .Where(s => s.IsAvailable)
                .Select(s => new StaffDropdownItem
                {
                    StaffId = s.Id,
                    FullName = s.User.FullName,
                    Specialization = s.Specialization
                })
                .ToListAsync();

            var vm = new BookAppointmentViewModel
            {
                AvailableServices = services,
                AvailableStaff = staff,
                AppointmentDate = DateTime.Today.AddDays(1)
            };
            return View(vm);
        }

        // ── POST: /Appointment/Book ─────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Book(BookAppointmentViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                vm.AvailableServices = await _db.Services.Where(s => s.IsActive).ToListAsync();
                vm.AvailableStaff = await _db.Staff.Include(s => s.User)
                    .Where(s => s.IsAvailable)
                    .Select(s => new StaffDropdownItem { StaffId = s.Id, FullName = s.User.FullName, Specialization = s.Specialization })
                    .ToListAsync();
                return View(vm);
            }

            var time = TimeSpan.Parse(vm.AppointmentTime);

            // Double-booking check
            var available = await _appointmentService.IsSlotAvailableAsync(
                vm.ServiceId, vm.AppointmentDate, time, vm.StaffId);

            if (!available)
            {
                ModelState.AddModelError("", "This time slot is already booked. Please choose a different time.");
                vm.AvailableServices = await _db.Services.Where(s => s.IsActive).ToListAsync();
                return View(vm);
            }

            var userId = _userManager.GetUserId(User)!;
            var appt = await _appointmentService.BookAsync(userId, vm);

            TempData["Success"] = $"Appointment booked successfully! Your queue number is #{appt.Queue?.QueueNumber}.";
            return RedirectToAction("MyAppointments");
        }

        // ── GET: /Appointment/GetTimeSlots?serviceId=1&date=2025-06-01 ─────
        // AJAX endpoint — returns JSON list of available HH:mm slots
        [HttpGet]
        public async Task<IActionResult> GetTimeSlots(int serviceId, string date, int? staffId)
        {
            if (!DateTime.TryParse(date, out var parsedDate))
                return BadRequest("Invalid date");

            var slots = await _appointmentService.GetAvailableTimeSlotsAsync(serviceId, parsedDate, staffId);
            return Json(slots);
        }

        // ── GET: /Appointment/MyAppointments ──────────────────────────────
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> MyAppointments()
        {
            var userId = _userManager.GetUserId(User)!;
            var appointments = await _db.Appointments
                .Include(a => a.Service)
                .Include(a => a.Staff).ThenInclude(s => s!.User)
                .Include(a => a.Queue)
                .Where(a => a.CustomerId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }

        // ── GET: /Appointment/Details/5 ───────────────────────────────────
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var appt = await _db.Appointments
                .Include(a => a.Service)
                .Include(a => a.Staff).ThenInclude(s => s!.User)
                .Include(a => a.Customer)
                .Include(a => a.Queue)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appt == null) return NotFound();

            // Customer can only see their own; Staff/Admin can see all
            if (!User.IsInRole("Admin") && !User.IsInRole("Staff") && appt.CustomerId != userId)
                return Forbid();

            return View(appt);
        }

        // ── POST: /Appointment/Cancel/5 ───────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var success = await _appointmentService.CancelAsync(id, userId);

            TempData[success ? "Success" : "Error"] = success
                ? "Appointment cancelled successfully."
                : "Unable to cancel this appointment.";

            return RedirectToAction("MyAppointments");
        }

        // ── GET: /Appointment/Reschedule/5 ────────────────────────────────
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Reschedule(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var appt = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == id && a.CustomerId == userId);
            if (appt == null) return NotFound();

            var vm = new RescheduleViewModel
            {
                AppointmentId = id,
                NewDate = appt.AppointmentDate.AddDays(1)
            };
            return View(vm);
        }

        // ── POST: /Appointment/Reschedule ─────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Reschedule(RescheduleViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var userId = _userManager.GetUserId(User)!;
            var newTime = TimeSpan.Parse(vm.NewTime);
            var success = await _appointmentService.RescheduleAsync(vm.AppointmentId, userId, vm.NewDate, newTime);

            TempData[success ? "Success" : "Error"] = success
                ? "Appointment rescheduled successfully."
                : "That time slot is not available. Please choose another.";

            return RedirectToAction("MyAppointments");
        }
    }
}
