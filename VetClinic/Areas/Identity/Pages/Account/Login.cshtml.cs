using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetClinic.Models;

namespace VetClinic.Areas.Identity.Pages.Account
{
    // Replaces Identity's built-in login page so it can have our own design.
    // The login itself is still done by Identity's SignInManager.
    [AllowAnonymous]
    public class LoginModel(
        SignInManager<ApplicationUser> signInManager,
        ILogger<LoginModel> logger) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Email is required.")]
            [EmailAddress(ErrorMessage = "Enter a valid email address.")]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required.")]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Remember me")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            // Start clean: remove any half-finished external login.
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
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

            var result = await signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);
            if (result.Succeeded)
            {
                logger.LogInformation("User logged in: {Email}", Input.Email);
                return LocalRedirect(returnUrl);
            }

            // The same message for a wrong email and a wrong password,
            // so the page doesn't reveal which emails have an account.
            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "This account is locked. Please contact the clinic."
                : "Wrong email or password.");
            return Page();
        }
    }
}
