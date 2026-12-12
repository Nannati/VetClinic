using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Models
{
    // The admin's "edit appointment" form. Pet and service stay the same;
    // vet, day, time and the owner's note can be changed.
    public class AppointmentEditViewModel
    {
        [Required(ErrorMessage = "{0} is required.")]
        [Display(Name = "Veterinarian")]
        public int? VeterinarianId { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Day")]
        public DateOnly? Date { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeOnly? Time { get; set; }

        [StringLength(500, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Owner's Note")]
        public string? OwnerNote { get; set; }

        // Shown on the page only (not posted back).
        public Appointment? Appointment { get; set; }
        public List<SelectListItem> Vets { get; set; } = [];
    }
}
