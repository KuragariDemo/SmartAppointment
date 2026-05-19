using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAppointment.Models
{
    /// <summary>
    /// Extended profile for Customer role users.
    /// One-to-one with ApplicationUser.
    /// </summary>
    public class CustomerProfile
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(10)]
        public string? Gender { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(50)]
        [Display(Name = "Postal Code")]
        public string? PostalCode { get; set; }

        [StringLength(500)]
        [Display(Name = "Medical Notes")]
        public string? MedicalNotes { get; set; }

        [Display(Name = "Total Appointments")]
        public int TotalAppointments { get; set; } = 0;

        // Navigation
        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; } = null!;
    }
}
