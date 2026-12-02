using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // The project supports a single clinic, so this table holds one row.
    public class Clinic
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Clinic Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number."), StringLength(20, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        public ICollection<ClinicWorkingHour> WorkingHours { get; set; } = new List<ClinicWorkingHour>();
    }
}
