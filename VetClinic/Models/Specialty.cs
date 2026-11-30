using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A vet's area of expertise (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...).
    public class Specialty
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Uzmanlık Alanı")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    }
}
