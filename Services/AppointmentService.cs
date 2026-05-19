using Microsoft.EntityFrameworkCore;
using SmartAppointment.Data;
using SmartAppointment.Models;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Services
{
    /// <summary>
    /// Handles all business logic for appointments:
    /// availability checking, booking, cancellation, rescheduling, notifications.
    /// </summary>
    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _db;

        public AppointmentService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Returns a list of HH:mm time slots that are still available
        /// for the given service, date, and optional staff member.
        /// </summary>
        public async Task<List<string>> GetAvailableTimeSlotsAsync(int serviceId, DateTime date, int? staffId)
        {
            var service = await _db.Services.FindAsync(serviceId);
            if (service == null) return new List<string>();

            // Business hours: 09:00 – 17:00
            var startHour = new TimeSpan(9, 0, 0);
            var endHour = new TimeSpan(17, 0, 0);
            var duration = TimeSpan.FromMinutes(service.DurationMinutes);

            // All booked slots for this day
            var booked = await _db.Appointments
                .Where(a => a.ServiceId == serviceId
                         && a.AppointmentDate.Date == date.Date
                         && (staffId == null || a.StaffId == staffId)
                         && a.Status != AppointmentStatus.Cancelled)
                .Select(a => a.AppointmentTime)
                .ToListAsync();

            var slots = new List<string>();
            var current = startHour;
            while (current + duration <= endHour)
            {
                if (!booked.Contains(current))
                    slots.Add(current.ToString(@"hh\:mm"));
                current = current.Add(duration);
            }
            return slots;
        }

        /// <summary>
        /// Returns true if the specific date/time slot is free (no conflicting appointment).
        /// </summary>
        public async Task<bool> IsSlotAvailableAsync(int serviceId, DateTime date, TimeSpan time, int? staffId, int? excludeId = null)
        {
            return !await _db.Appointments.AnyAsync(a =>
                a.ServiceId == serviceId &&
                a.AppointmentDate.Date == date.Date &&
                a.AppointmentTime == time &&
                (staffId == null || a.StaffId == staffId) &&
                a.Status != AppointmentStatus.Cancelled &&
                (excludeId == null || a.Id != excludeId));
        }

        /// <summary>
        /// Creates a new appointment and auto-generates a queue record.
        /// Also sends a booking confirmation notification.
        /// </summary>
        public async Task<Appointment> BookAsync(string customerId, BookAppointmentViewModel vm)
        {
            var time = TimeSpan.Parse(vm.AppointmentTime);

            var appointment = new Appointment
            {
                CustomerId = customerId,
                ServiceId = vm.ServiceId,
                StaffId = vm.StaffId,
                AppointmentDate = vm.AppointmentDate,
                AppointmentTime = time,
                Notes = vm.Notes,
                Status = AppointmentStatus.Confirmed,
                CreatedAt = DateTime.Now
            };
            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();

            // Auto-generate queue number for today's date
            var todayMax = await _db.Queues
                .Where(q => q.GeneratedAt.Date == DateTime.Today)
                .MaxAsync(q => (int?)q.QueueNumber) ?? 0;

            var service = await _db.Services.FindAsync(vm.ServiceId);
            var waitingCount = await _db.Queues
                .CountAsync(q => q.Status == QueueStatus.Waiting && q.GeneratedAt.Date == DateTime.Today);

            var queue = new Queue
            {
                AppointmentId = appointment.Id,
                QueueNumber = todayMax + 1,
                Status = QueueStatus.Waiting,
                EstimatedWaitMinutes = waitingCount * (service?.DurationMinutes ?? 30),
                GeneratedAt = DateTime.Now
            };
            _db.Queues.Add(queue);

            // Update customer total
            var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == customerId);
            if (profile != null) profile.TotalAppointments++;

            await _db.SaveChangesAsync();

            // Notification
            var svc = await _db.Services.FindAsync(vm.ServiceId);
            await SendNotificationAsync(customerId,
                "Booking Confirmed!",
                $"Your appointment for {svc?.Name} on {vm.AppointmentDate:dd MMM yyyy} at {vm.AppointmentTime} has been confirmed. Your queue number is #{queue.QueueNumber}.",
                NotificationType.BookingConfirmed,
                appointment.Id);

            return appointment;
        }

        /// <summary>
        /// Cancels an appointment (only the owner or Admin can cancel).
        /// </summary>
        public async Task<bool> CancelAsync(int appointmentId, string userId)
        {
            var appt = await _db.Appointments
                .Include(a => a.Queue)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appt == null || (appt.CustomerId != userId)) return false;
            if (appt.Status == AppointmentStatus.Completed) return false;

            appt.Status = AppointmentStatus.Cancelled;
            appt.UpdatedAt = DateTime.Now;

            if (appt.Queue != null)
                appt.Queue.Status = QueueStatus.Skipped;

            await _db.SaveChangesAsync();

            await SendNotificationAsync(userId,
                "Appointment Cancelled",
                $"Your appointment on {appt.AppointmentDate:dd MMM yyyy} at {appt.AppointmentTime:hh\\:mm} has been cancelled.",
                NotificationType.BookingCancelled,
                appointmentId);

            return true;
        }

        /// <summary>
        /// Reschedules an appointment to a new date/time if the slot is free.
        /// </summary>
        public async Task<bool> RescheduleAsync(int appointmentId, string userId, DateTime newDate, TimeSpan newTime)
        {
            var appt = await _db.Appointments.FindAsync(appointmentId);
            if (appt == null || appt.CustomerId != userId) return false;

            var available = await IsSlotAvailableAsync(appt.ServiceId, newDate, newTime, appt.StaffId, appointmentId);
            if (!available) return false;

            appt.AppointmentDate = newDate;
            appt.AppointmentTime = newTime;
            appt.Status = AppointmentStatus.Rescheduled;
            appt.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Creates an in-app notification record.
        /// </summary>
        public async Task SendNotificationAsync(string userId, string title, string message, NotificationType type, int? appointmentId = null)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                AppointmentId = appointmentId,
                SentAt = DateTime.Now,
                IsRead = false
            });
            await _db.SaveChangesAsync();
        }
    }
}
