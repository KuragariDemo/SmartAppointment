using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAppointment.Models
{
    public enum NotificationType
    {
        BookingConfirmed,
        BookingCancelled,
        QueueCalled,
        AppointmentReminder,
        General
    }

    /// <summary>
    /// In-app notification sent to a user.
    /// Many-to-one: Notification → ApplicationUser
    /// </summary>
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;

        public NotificationType Type { get; set; } = NotificationType.General;

        [Display(Name = "Is Read")]
        public bool IsRead { get; set; } = false;

        [Display(Name = "Sent At")]
        public DateTime SentAt { get; set; } = DateTime.Now;

        [Display(Name = "Read At")]
        public DateTime? ReadAt { get; set; }

        public int? AppointmentId { get; set; }

        // Navigation
        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; } = null!;
    }
}
