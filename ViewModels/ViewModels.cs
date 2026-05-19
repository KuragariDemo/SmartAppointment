using System.ComponentModel.DataAnnotations;
using SmartAppointment.Models;

namespace SmartAppointment.ViewModels
{
    // ─────────────────────────────────────────────────────────────────────────
    // APPOINTMENT VIEW MODELS
    // ─────────────────────────────────────────────────────────────────────────

    public class BookAppointmentViewModel
    {
        [Required]
        [Display(Name = "Service")]
        public int ServiceId { get; set; }

        [Display(Name = "Staff Member")]
        public int? StaffId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime AppointmentDate { get; set; } = DateTime.Today.AddDays(1);

        [Required]
        [Display(Name = "Time Slot")]
        public string AppointmentTime { get; set; } = "09:00";

        [StringLength(1000)]
        [Display(Name = "Notes (optional)")]
        public string? Notes { get; set; }

        // For dropdowns
        public List<Service> AvailableServices { get; set; } = new();
        public List<StaffDropdownItem> AvailableStaff { get; set; } = new();
        public List<string> AvailableTimeSlots { get; set; } = new();
    }

    public class StaffDropdownItem
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
    }

    public class RescheduleViewModel
    {
        public int AppointmentId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "New Date")]
        public DateTime NewDate { get; set; }

        [Required]
        [Display(Name = "New Time")]
        public string NewTime { get; set; } = "09:00";

        [StringLength(500)]
        [Display(Name = "Reason for Reschedule")]
        public string? Reason { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // DASHBOARD VIEW MODELS
    // ─────────────────────────────────────────────────────────────────────────

    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalStaff { get; set; }
        public int TodayAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int CompletedToday { get; set; }
        public int ActiveQueueCount { get; set; }
        public decimal TodayRevenue { get; set; }
        public List<Appointment> RecentAppointments { get; set; } = new();
        public List<ChartDataPoint> WeeklyAppointments { get; set; } = new();
        public List<ChartDataPoint> StatusDistribution { get; set; } = new();
    }

    public class CustomerDashboardViewModel
    {
        public string CustomerName { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int UpcomingAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public List<Appointment> UpcomingList { get; set; } = new();
        public Queue? CurrentQueuePosition { get; set; }
        public Appointment? TodayAppointment { get; set; }
    }

    public class StaffDashboardViewModel
    {
        public string StaffName { get; set; } = string.Empty;
        public int TodayTotal { get; set; }
        public int Completed { get; set; }
        public int Waiting { get; set; }
        public List<Appointment> TodayAppointments { get; set; } = new();
        public List<Queue> ActiveQueue { get; set; } = new();
    }

    public class ChartDataPoint
    {
        public string Label { get; set; } = string.Empty;
        public int Value { get; set; }
        public string Color { get; set; } = "#4f46e5";
    }

    // ─────────────────────────────────────────────────────────────────────────
    // QUEUE VIEW MODELS
    // ─────────────────────────────────────────────────────────────────────────

    public class QueueStatusViewModel
    {
        public int QueueNumber { get; set; }
        public int Position { get; set; }
        public int EstimatedWaitMinutes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public int CurrentServing { get; set; }
        public int TotalInQueue { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PROFILE VIEW MODEL
    // ─────────────────────────────────────────────────────────────────────────

    public class UserProfileViewModel
    {
        [Required]
        [Display(Name = "Full Name")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        public string? Gender { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? City { get; set; }
    }
}
