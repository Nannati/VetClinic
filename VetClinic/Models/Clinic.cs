using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // The project supports a single clinic, so this table holds one row.
    public class Clinic
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Klinik Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        [Display(Name = "Adres")]
        public string? Address { get; set; }

        [Phone, StringLength(20)]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        public ICollection<ClinicWorkingHour> WorkingHours { get; set; } = new List<ClinicWorkingHour>();
    }
}
