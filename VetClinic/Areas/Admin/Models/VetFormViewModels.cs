using System.ComponentModel.DataAnnotations;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Models
{
    // Form fields shared by "add vet" and "edit vet".
    public class VetEditViewModel
    {
        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Title")]
        public string? Title { get; set; }

        [StringLength(1000, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "About")]
        public string? Bio { get; set; }

        // Ids of the ticked checkboxes.
        public List<int> SpecialtyIds { get; set; } = [];
        public List<int> ServiceIds { get; set; } = [];

        // Specialties that are not in the list yet, typed by the admin (comma-separated).
        [StringLength(300, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "New Specialties")]
        public string? NewSpecialties { get; set; }

        [Display(Name = "Profile Photo (optional)")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the current photo")]
        public bool RemovePhoto { get; set; }

        // Edit only: the photo shown above the file field (not posted back).
        public string? CurrentPhotoUrl { get; set; }
    }

    // Adding a vet also needs the login account details.
    public class VetCreateViewModel : VetEditViewModel
    {
        [Required(ErrorMessage = "{0} is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} must be at least {2} characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;
    }

    public class AvailabilityFormViewModel
    {
        [Required(ErrorMessage = "{0} is required.")]
        [Display(Name = "Day")]
        public DayOfWeek? DayOfWeek { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Display(Name = "Start")]
        public TimeOnly? StartTime { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Display(Name = "End")]
        public TimeOnly? EndTime { get; set; }
    }

    // The vet page: the vet's details plus the "add hours" form.
    public class VetDetailsViewModel
    {
        public Veterinarian Vet { get; set; } = null!;
        public AvailabilityFormViewModel NewHours { get; set; } = new();
    }
}
