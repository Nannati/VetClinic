using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A vet's area of expertise (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...).
    public class Specialty
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    }
}
