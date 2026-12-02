using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models
{
    // Identity's user table, extended with the fields this app needs.
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "{0} is required."), StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        // Pets owned by this user (only used for the member role).
        public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    }
}
