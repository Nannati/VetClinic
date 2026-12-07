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

        // Age shown on the pages. It has no setter, so EF Core doesn't make it a column.
        public string AgeText
        {
            get
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                var months = (today.Year - BirthDate.Year) * 12 + today.Month - BirthDate.Month;
                if (today.Day < BirthDate.Day) months--; // this month isn't complete yet

                if (months < 1) return "Less than 1 month old";
                if (months < 12) return months == 1 ? "1 month old" : $"{months} months old";
                var years = months / 12;
                return years == 1 ? "1 year old" : $"{years} years old";
            }
        }

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
