using Microsoft.EntityFrameworkCore;
using SmartAppointment.Data;
using SmartAppointment.Models;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Services
{
    public class QueueService : IQueueService
    {
        private readonly ApplicationDbContext _db;
        public QueueService(ApplicationDbContext db) { _db = db; }

        /// <summary>
        /// Returns queue status for the customer's active appointment today.
        /// </summary>
        public async Task<QueueStatusViewModel?> GetCustomerQueueStatusAsync(string userId)
        {
            var queue = await _db.Queues
                .Include(q => q.Appointment)
                    .ThenInclude(a => a.Service)
                .Where(q => q.Appointment.CustomerId == userId
                         && q.Appointment.AppointmentDate.Date == DateTime.Today
                         && q.Status != QueueStatus.Done
                         && q.Status != QueueStatus.Skipped)
                .FirstOrDefaultAsync();

            if (queue == null) return null;

            // How many people are ahead?
            var position = await _db.Queues.CountAsync(q =>
                q.QueueNumber < queue.QueueNumber &&
                q.GeneratedAt.Date == DateTime.Today &&
                q.Status == QueueStatus.Waiting);

            var currentServing = await _db.Queues
                .Where(q => q.Status == QueueStatus.Serving && q.GeneratedAt.Date == DateTime.Today)
                .Select(q => q.QueueNumber)
                .FirstOrDefaultAsync();

            var totalInQueue = await _db.Queues.CountAsync(q =>
                q.GeneratedAt.Date == DateTime.Today &&
                (q.Status == QueueStatus.Waiting || q.Status == QueueStatus.Serving));

            return new QueueStatusViewModel
            {
                QueueNumber = queue.QueueNumber,
                Position = position + 1,
                EstimatedWaitMinutes = position * (queue.Appointment.Service?.DurationMinutes ?? 30),
                Status = queue.Status.ToString(),
                ServiceName = queue.Appointment.Service?.Name ?? "",
                CurrentServing = currentServing,
                TotalInQueue = totalInQueue
            };
        }

        public async Task<List<Queue>> GetTodayActiveQueueAsync()
        {
            return await _db.Queues
                .Include(q => q.Appointment)
                    .ThenInclude(a => a.Customer)
                .Include(q => q.Appointment)
                    .ThenInclude(a => a.Service)
                .Where(q => q.GeneratedAt.Date == DateTime.Today
                         && q.Status != QueueStatus.Done
                         && q.Status != QueueStatus.Skipped)
                .OrderBy(q => q.QueueNumber)
                .ToListAsync();
        }

        public async Task<bool> UpdateQueueStatusAsync(int queueId, QueueStatus newStatus)
        {
            var queue = await _db.Queues.FindAsync(queueId);
            if (queue == null) return false;

            queue.Status = newStatus;
            if (newStatus == QueueStatus.Called) queue.CalledAt = DateTime.Now;
            if (newStatus == QueueStatus.Serving) queue.ServedAt = DateTime.Now;
            if (newStatus == QueueStatus.Done)
            {
                queue.CompletedAt = DateTime.Now;
                // Also update the appointment status
                var appt = await _db.Appointments.FindAsync(queue.AppointmentId);
                if (appt != null) appt.Status = AppointmentStatus.Completed;
            }

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<Queue?> GetCurrentServingAsync()
        {
            return await _db.Queues
                .Include(q => q.Appointment)
                    .ThenInclude(a => a.Customer)
                .Include(q => q.Appointment)
                    .ThenInclude(a => a.Service)
                .Where(q => q.Status == QueueStatus.Serving && q.GeneratedAt.Date == DateTime.Today)
                .FirstOrDefaultAsync();
        }
    }
}
