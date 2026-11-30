using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Opening hours of the clinic for one day of the week.
    public class ClinicWorkingHour
    {
        public int Id { get; set; }

        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek DayOfWeek { get; set; }

        [Display(Name = "Açılış Saati")]
        public TimeOnly OpenTime { get; set; }

        [Display(Name = "Kapanış Saati")]
        public TimeOnly CloseTime { get; set; }

        [Display(Name = "Kapalı")]
        public bool IsClosed { get; set; }
    }
}
