using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SmartAppointment.Data;
using SmartAppointment.Models;

namespace SmartAppointment.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser>  _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole>     _roleManager;
        private readonly ApplicationDbContext          _db;
        private readonly ILogger<RegisterModel>        _logger;

        public RegisterModel(
            UserManager<ApplicationUser>  userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole>     roleManager,
            ApplicationDbContext          db,
            ILogger<RegisterModel>        logger)
        {
            _userManager   = userManager;
            _signInManager = signInManager;
            _roleManager   = roleManager;
            _db            = db;
            _logger        = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters.")]
            [Display(Name = "Full Name")]
            public string FullName { get; set; } = string.Empty;

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Phone]
            [Display(Name = "Phone Number")]
            public string? PhoneNumber { get; set; }

            [Required]
            [StringLength(100, ErrorMessage = "Password must be at least {2} characters.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "Passwords do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl ?? Url.Content("~/");

            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName     = Input.Email,
                    Email        = Input.Email,
                    FullName     = Input.FullName,
                    PhoneNumber  = Input.PhoneNumber,
                    IsActive     = true,
                    CreatedAt    = DateTime.Now,
                    EmailConfirmed = true // Skip email confirmation for dev
                };

                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("New user {Email} registered.", Input.Email);

                    // Assign Customer role by default
                    if (!await _roleManager.RoleExistsAsync("Customer"))
                        await _roleManager.CreateAsync(new IdentityRole("Customer"));

                    await _userManager.AddToRoleAsync(user, "Customer");

                    // Create CustomerProfile automatically
                    _db.CustomerProfiles.Add(new CustomerProfile
                    {
                        UserId = user.Id
                    });
                    await _db.SaveChangesAsync();

                    // Sign the user in immediately
                    await _signInManager.SignInAsync(user, isPersistent: false);

                    // Redirect customers to their dashboard
                    return LocalRedirect("/Home/Dashboard");
                }

                // Show identity errors on the form
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }
    }
}
