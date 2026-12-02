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
            [Required(ErrorMessage = "Ad soyad zorunludur.")]
            [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
            [Display(Name = "Ad Soyad")]
            public string FullName { get; set; } = string.Empty;

            [Required(ErrorMessage = "E-posta zorunludur.")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
            [Display(Name = "E-posta")]
            public string Email { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
            [Display(Name = "Telefon")]
            public string? PhoneNumber { get; set; }

            [Required(ErrorMessage = "Şifre zorunludur.")]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
            [DataType(DataType.Password)]
            [Display(Name = "Şifre")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Şifre (Tekrar)")]
            [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            // Only allow redirects inside this site (prevents open-redirect attacks).
            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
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
                    // Identity's own messages are in English; the common ones get a Turkish version.
                    var message = error.Code == "DuplicateUserName" || error.Code == "DuplicateEmail"
                        ? "Bu e-posta adresiyle zaten bir hesap var."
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
