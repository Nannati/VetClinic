using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // The vet's note for a completed appointment (one note per appointment).
    public class ExaminationNote
    {
        public int Id { get; set; }

        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [Required, StringLength(500)]
        [Display(Name = "Teşhis")]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Tedavi")]
        public string? Treatment { get; set; }

        [StringLength(2000)]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
