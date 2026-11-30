using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A weekly time window when a vet accepts appointments, e.g. Monday 09:00-12:00.
    public class VetAvailability
    {
        public int Id { get; set; }

        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek DayOfWeek { get; set; }

        [Display(Name = "Başlangıç")]
        public TimeOnly StartTime { get; set; }

        [Display(Name = "Bitiş")]
        public TimeOnly EndTime { get; set; }
    }
}
