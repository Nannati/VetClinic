using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Pet
    {
        public int Id { get; set; }

        // The owner (member role). Used to make sure users only see their own pets.
        [Required]
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} is required."), StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Species")]
        public string Species { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Breed")]
        public string? Breed { get; set; }

        [Display(Name = "Birth Date")]
        public DateOnly BirthDate { get; set; }

        [Range(0.01, 1000, ErrorMessage = "Weight must be between 0.01 and 1000 kg.")]
        [Display(Name = "Weight (kg)")]
        public decimal WeightKg { get; set; }

        [StringLength(260, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Photo")]
        public string? PhotoPath { get; set; }

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
