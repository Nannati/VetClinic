using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A vet working at the clinic. Each vet is linked to a login account (role "Veteriner").
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Title")]
        public string? Title { get; set; }

        [StringLength(1000, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "About")]
        public string? Bio { get; set; }

        // File name of the profile photo in wwwroot/uploads/vets (null = no photo uploaded).
        // The photo is public: it is shown on the home page.
        [StringLength(100)]
        public string? PhotoPath { get; set; }

        // Many-to-many: a vet has several specialties and offers several services.
        public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
        public ICollection<ClinicService> Services { get; set; } = new List<ClinicService>();

        public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
