using System.ComponentModel.DataAnnotations;

namespace VetClinic.Areas.Admin.Models
{
    public class ClinicFormViewModel
    {
        [Required(ErrorMessage = "{0} is required.")]
        [StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Clinic Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "{0} can be at most {1} characters.")]
        public string? Address { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number.")]
        [StringLength(20, ErrorMessage = "{0} can be at most {1} characters.")]
        public string? Phone { get; set; }

        public List<ClinicDayViewModel> Days { get; set; } = [];
    }

    public class ClinicDayViewModel
    {
        public DayOfWeek Day { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Display(Name = "Opening time")]
        public TimeOnly? Open { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Display(Name = "Closing time")]
        public TimeOnly? Close { get; set; }

        [Display(Name = "Closed")]
        public bool IsClosed { get; set; }
    }
}
