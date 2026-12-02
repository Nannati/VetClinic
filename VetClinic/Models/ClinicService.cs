using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A service the clinic offers (examination, vaccination, dental cleaning...).
    public class ClinicService
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Service Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Range(5, 480, ErrorMessage = "Duration must be between 5 and 480 minutes.")]
        [Display(Name = "Duration (minutes)")]
        public int DurationMinutes { get; set; }

        [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100,000.")]
        [Display(Name = "Price (₺)")]
        public decimal Price { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // Vets who can perform this service (many-to-many).
        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    }
}
