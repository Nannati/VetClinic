using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // One vaccine given to a pet, with the date of the next dose.
    public class Vaccination
    {
        public int Id { get; set; }

        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string VaccineName { get; set; } = string.Empty;

        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly DateGiven { get; set; }

        [Display(Name = "Sonraki Doz Tarihi")]
        public DateOnly? NextDoseDate { get; set; }

        [StringLength(500)]
        [Display(Name = "Not")]
        public string? Notes { get; set; }
    }
}
