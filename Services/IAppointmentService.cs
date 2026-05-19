using SmartAppointment.Models;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Services
{
    public interface IAppointmentService
    {
        Task<List<string>> GetAvailableTimeSlotsAsync(int serviceId, DateTime date, int? staffId);
        Task<bool> IsSlotAvailableAsync(int serviceId, DateTime date, TimeSpan time, int? staffId, int? excludeId = null);
        Task<Appointment> BookAsync(string customerId, BookAppointmentViewModel vm);
        Task<bool> CancelAsync(int appointmentId, string userId);
        Task<bool> RescheduleAsync(int appointmentId, string userId, DateTime newDate, TimeSpan newTime);
        Task SendNotificationAsync(string userId, string title, string message, NotificationType type, int? appointmentId = null);
    }
}
