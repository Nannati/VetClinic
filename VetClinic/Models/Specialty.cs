using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A vet's area of expertise (small animals, exotic animals, surgery, dermatology...).
    public class Specialty
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Specialty")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    }
}
