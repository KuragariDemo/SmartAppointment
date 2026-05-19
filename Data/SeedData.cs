using Microsoft.AspNetCore.Identity;
using SmartAppointment.Models;

namespace SmartAppointment.Data
{
    /// <summary>
    /// Seeds roles and a default admin user on application startup.
    /// Called from Program.cs.
    /// </summary>
    public static class SeedData
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // ── 1. Create Roles ──────────────────────────────────────────
            string[] roles = { "Admin", "Staff", "Customer" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // ── 2. Seed Admin User ───────────────────────────────────────
            const string adminEmail = "admin@smartqueue.com";
            const string adminPassword = "Admin@123456";

            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            // ── 3. Seed a Demo Staff User ────────────────────────────────
            const string staffEmail = "staff@smartqueue.com";
            if (await userManager.FindByEmailAsync(staffEmail) == null)
            {
                var staff = new ApplicationUser
                {
                    UserName = staffEmail,
                    Email = staffEmail,
                    FullName = "Demo Staff",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                var result = await userManager.CreateAsync(staff, "Staff@123456");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(staff, "Staff");
            }
        }
    }
}
