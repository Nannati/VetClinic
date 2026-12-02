using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // The project supports a single clinic, so this table holds one row.
    public class Clinic
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Adres")]
        public string? Address { get; set; }

        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin."), StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        public ICollection<ClinicWorkingHour> WorkingHours { get; set; } = new List<ClinicWorkingHour>();
    }
}
