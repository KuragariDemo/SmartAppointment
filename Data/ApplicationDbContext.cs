using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmartAppointment.Models;

namespace SmartAppointment.Data
{
    /// <summary>
    /// Main database context. Extends IdentityDbContext so Identity tables
    /// (AspNetUsers, AspNetRoles, etc.) are automatically included.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // Application Tables
        public DbSet<CustomerProfile> CustomerProfiles { get; set; }
        public DbSet<Staff> Staff { get; set; }
        public DbSet<Service> Services { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<Queue> Queues { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // MUST call base for Identity tables

            // ── ApplicationUser → CustomerProfile (1:1) ──────────────────
            builder.Entity<ApplicationUser>()
                .HasOne(u => u.CustomerProfile)
                .WithOne(cp => cp.User)
                .HasForeignKey<CustomerProfile>(cp => cp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── ApplicationUser → Staff (1:1) ────────────────────────────
            builder.Entity<ApplicationUser>()
                .HasOne(u => u.StaffProfile)
                .WithOne(s => s.User)
                .HasForeignKey<Staff>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── ApplicationUser → Appointments (1:many) ──────────────────
            builder.Entity<Appointment>()
                .HasOne(a => a.Customer)
                .WithMany(u => u.Appointments)
                .HasForeignKey(a => a.CustomerId)
                .OnDelete(DeleteBehavior.Restrict); // prevent cascade delete

            // ── Service → Appointments (1:many) ──────────────────────────
            builder.Entity<Appointment>()
                .HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // ── Staff → Appointments (1:many, nullable) ───────────────────
            builder.Entity<Appointment>()
                .HasOne(a => a.Staff)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.StaffId)
                .OnDelete(DeleteBehavior.SetNull);

            // ── Appointment → Queue (1:1) ─────────────────────────────────
            builder.Entity<Queue>()
                .HasOne(q => q.Appointment)
                .WithOne(a => a.Queue)
                .HasForeignKey<Queue>(q => q.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── ApplicationUser → Notifications (1:many) ─────────────────
            builder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Decimal precision for Service.Price
            builder.Entity<Service>()
                .Property(s => s.Price)
                .HasPrecision(10, 2);

            // Seed initial services
            builder.Entity<Service>().HasData(
                new Service { Id = 1, Name = "General Consultation", Description = "30-minute general health consultation", DurationMinutes = 30, Price = 50.00m, Category = "Medical", IsActive = true, CreatedAt = new DateTime(2025, 1, 1) },
                new Service { Id = 2, Name = "Haircut & Style", Description = "Professional haircut and styling", DurationMinutes = 45, Price = 25.00m, Category = "Salon", IsActive = true, CreatedAt = new DateTime(2025, 1, 1) },
                new Service { Id = 3, Name = "Dental Checkup", Description = "Routine dental examination and cleaning", DurationMinutes = 60, Price = 80.00m, Category = "Dental", IsActive = true, CreatedAt = new DateTime(2025, 1, 1) },
                new Service { Id = 4, Name = "Legal Consultation", Description = "One-hour legal advice session", DurationMinutes = 60, Price = 150.00m, Category = "Legal", IsActive = true, CreatedAt = new DateTime(2025, 1, 1) },
                new Service { Id = 5, Name = "Massage Therapy", Description = "Full body therapeutic massage", DurationMinutes = 90, Price = 75.00m, Category = "Wellness", IsActive = true, CreatedAt = new DateTime(2025, 1, 1) }
            );
        }
    }
}
