using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAppointment.Models
{
    public enum QueueStatus
    {
        Waiting,
        Called,
        Serving,
        Done,
        Skipped
    }

    /// <summary>
    /// Live queue entry generated when an appointment is confirmed.
    /// One-to-one with Appointment.
    /// </summary>
    public class Queue
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AppointmentId { get; set; }

        [Required]
        [Display(Name = "Queue Number")]
        public int QueueNumber { get; set; }

        [Display(Name = "Status")]
        public QueueStatus Status { get; set; } = QueueStatus.Waiting;

        [Display(Name = "Estimated Wait (minutes)")]
        public int EstimatedWaitMinutes { get; set; }

        [Display(Name = "Generated At")]
        public DateTime GeneratedAt { get; set; } = DateTime.Now;

        [Display(Name = "Called At")]
        public DateTime? CalledAt { get; set; }

        [Display(Name = "Served At")]
        public DateTime? ServedAt { get; set; }

        [Display(Name = "Completed At")]
        public DateTime? CompletedAt { get; set; }

        // Navigation
        [ForeignKey("AppointmentId")]
        public Appointment Appointment { get; set; } = null!;
    }
}
