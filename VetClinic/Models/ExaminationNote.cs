using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // The vet's note for a completed appointment (one note per appointment).
    public class ExaminationNote
    {
        public int Id { get; set; }

        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(500, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Diagnosis")]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Treatment")]
        public string? Treatment { get; set; }

        [StringLength(2000, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
