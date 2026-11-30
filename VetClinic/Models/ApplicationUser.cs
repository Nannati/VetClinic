using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models
{
    // Identity's user table, extended with the fields this app needs.
    public class ApplicationUser : IdentityUser
    {
        [Required, StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        // Pets owned by this user (only used for the "Üye" role).
        public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    }
}
