using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // One vaccine given to a pet, with the date of the next dose.
    public class Vaccination
    {
        public int Id { get; set; }

        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Vaccine Name")]
        public string VaccineName { get; set; } = string.Empty;

        [Display(Name = "Date Given")]
        public DateOnly DateGiven { get; set; }

        [Display(Name = "Next Dose Date")]
        public DateOnly? NextDoseDate { get; set; }

        [StringLength(500, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Note")]
        public string? Notes { get; set; }
    }
}
