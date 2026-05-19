using SmartAppointment.Models;
using SmartAppointment.ViewModels;

namespace SmartAppointment.Services
{
    public interface IQueueService
    {
        Task<QueueStatusViewModel?> GetCustomerQueueStatusAsync(string userId);
        Task<List<Queue>> GetTodayActiveQueueAsync();
        Task<bool> UpdateQueueStatusAsync(int queueId, QueueStatus newStatus);
        Task<Queue?> GetCurrentServingAsync();
    }
}
