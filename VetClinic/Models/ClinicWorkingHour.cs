using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // Opening hours of the clinic for one day of the week.
    public class ClinicWorkingHour
    {
        public int Id { get; set; }

        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        [Display(Name = "Day")]
        public DayOfWeek DayOfWeek { get; set; }

        [Display(Name = "Opening Time")]
        public TimeOnly OpenTime { get; set; }

        [Display(Name = "Closing Time")]
        public TimeOnly CloseTime { get; set; }

        [Display(Name = "Closed")]
        public bool IsClosed { get; set; }
    }
}
