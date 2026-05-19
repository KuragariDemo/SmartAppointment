using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartAppointment.Models;
using SmartAppointment.Services;

namespace SmartAppointment.Controllers
{
    [Authorize]
    public class QueueController : Controller
    {
        private readonly IQueueService _queueService;
        private readonly UserManager<ApplicationUser> _userManager;

        public QueueController(IQueueService queueService, UserManager<ApplicationUser> userManager)
        {
            _queueService = queueService;
            _userManager = userManager;
        }

        // ── GET: /Queue/Track — Customer queue tracking page ──────────────
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Track()
        {
            var userId = _userManager.GetUserId(User)!;
            var status = await _queueService.GetCustomerQueueStatusAsync(userId);
            return View(status); // null if no active queue today
        }

        // ── GET: /Queue/Status — AJAX polling endpoint ─────────────────────
        // Returns JSON for real-time updates (polled every 15 seconds)
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Status()
        {
            var userId = _userManager.GetUserId(User)!;
            var status = await _queueService.GetCustomerQueueStatusAsync(userId);
            return Json(status);
        }

        // ── GET: /Queue/Board — Live queue display board (public) ──────────
        public async Task<IActionResult> Board()
        {
            var queue = await _queueService.GetTodayActiveQueueAsync();
            var current = await _queueService.GetCurrentServingAsync();
            ViewBag.CurrentServing = current;
            return View(queue);
        }

        // ── POST: /Queue/UpdateStatus — Staff action to move queue ──────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<IActionResult> UpdateStatus(int queueId, QueueStatus newStatus)
        {
            var success = await _queueService.UpdateQueueStatusAsync(queueId, newStatus);
            return Json(new { success, message = success ? "Queue updated" : "Error updating queue" });
        }

        // ── GET: /Queue/CurrentServing — AJAX: returns current serving number
        [HttpGet]
        public async Task<IActionResult> CurrentServing()
        {
            var current = await _queueService.GetCurrentServingAsync();
            return Json(new
            {
                number = current?.QueueNumber ?? 0,
                name = current?.Appointment?.Customer?.FullName ?? "-",
                service = current?.Appointment?.Service?.Name ?? "-"
            });
        }
    }
}
