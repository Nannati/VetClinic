using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Identity.Pages.Account
{
    // Replaces Identity's built-in register page so we can ask for the full name
    // and give every new user the "Uye" (pet owner) role.
    [AllowAnonymous]
    public class RegisterModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<RegisterModel> logger) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Full name is required.")]
            [StringLength(100, ErrorMessage = "Full name can be at most 100 characters.")]
            [Display(Name = "Full Name")]
            public string FullName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Email is required.")]
            [EmailAddress(ErrorMessage = "Enter a valid email address.")]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Enter a valid phone number.")]
            [Display(Name = "Phone")]
            public string? PhoneNumber { get; set; }

            [Required(ErrorMessage = "Password is required.")]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least {2} characters.")]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            // Only allow redirects inside this site (prevents open-redirect attacks).
            // Without a return address, users go to their own start page (see DashboardController).
            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Dashboard", new { area = "" })!;
            ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return Page();

            var user = new ApplicationUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                FullName = Input.FullName.Trim(),
                PhoneNumber = Input.PhoneNumber
            };

            var result = await userManager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    // The common Identity errors get a clearer message.
                    var message = error.Code == "DuplicateUserName" || error.Code == "DuplicateEmail"
                        ? "An account with this email already exists."
                        : error.Description;
                    ModelState.AddModelError(string.Empty, message);
                }
                return Page();
            }

            // Every self-registered user is a pet owner. Vets and admins are created by the admin.
            await userManager.AddToRoleAsync(user, Roles.Member);
            logger.LogInformation("New member registered: {Email}", user.Email);

            await signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(returnUrl);
        }
    }
}
