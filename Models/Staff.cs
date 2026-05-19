using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAppointment.Models
{
    /// <summary>
    /// Staff profile linked to a user account.
    /// One-to-many with Appointment (a staff member handles many appointments).
    /// </summary>
    public class Staff
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Specialization { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Bio { get; set; }

        [Display(Name = "Years of Experience")]
        [Range(0, 60)]
        public int YearsExperience { get; set; }

        [Display(Name = "Is Available")]
        public bool IsAvailable { get; set; } = true;

        [Display(Name = "Work Start Time")]
        public TimeSpan WorkStartTime { get; set; } = new TimeSpan(9, 0, 0);

        [Display(Name = "Work End Time")]
        public TimeSpan WorkEndTime { get; set; } = new TimeSpan(17, 0, 0);

        // Navigation
        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; } = null!;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
