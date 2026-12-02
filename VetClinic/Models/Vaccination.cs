using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // One vaccine given to a pet, with the date of the next dose.
    public class Vaccination
    {
        public int Id { get; set; }

        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        [Required(ErrorMessage = "{0} zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string VaccineName { get; set; } = string.Empty;

        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly DateGiven { get; set; }

        [Display(Name = "Sonraki Doz Tarihi")]
        public DateOnly? NextDoseDate { get; set; }

        [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Not")]
        public string? Notes { get; set; }
    }
}
