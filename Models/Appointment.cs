using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAppointment.Models
{
    public enum AppointmentStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Completed,
        NoShow,
        Rescheduled
    }

    /// <summary>
    /// Core appointment entity. Links customer, service, and staff.
    /// Many-to-one: Appointment → Customer (ApplicationUser)
    /// Many-to-one: Appointment → Service
    /// Many-to-one: Appointment → Staff
    /// One-to-one:  Appointment → Queue
    /// </summary>
    public class Appointment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CustomerId { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Service")]
        public int ServiceId { get; set; }

        [Display(Name = "Assigned Staff")]
        public int? StaffId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Appointment Date")]
        public DateTime AppointmentDate { get; set; }

        [Required]
        [Display(Name = "Appointment Time")]
        public TimeSpan AppointmentTime { get; set; }

        [Display(Name = "Status")]
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [StringLength(1000)]
        [Display(Name = "Customer Notes")]
        public string? Notes { get; set; }

        [StringLength(1000)]
        [Display(Name = "Staff Notes")]
        public string? StaffNotes { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        [ForeignKey("CustomerId")]
        public ApplicationUser Customer { get; set; } = null!;

        [ForeignKey("ServiceId")]
        public Service Service { get; set; } = null!;

        [ForeignKey("StaffId")]
        public Staff? Staff { get; set; }

        public Queue? Queue { get; set; }
    }
}
