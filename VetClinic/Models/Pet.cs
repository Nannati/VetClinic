using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Pet
    {
        public int Id { get; set; }

        // The owner (role "Üye"). Used to make sure users only see their own pets.
        [Required]
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        [Required(ErrorMessage = "{0} zorunludur."), StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur."), StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Türü")]
        public string Species { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Irkı")]
        public string? Breed { get; set; }

        [Display(Name = "Doğum Tarihi")]
        public DateOnly BirthDate { get; set; }

        [Range(0.01, 1000, ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal WeightKg { get; set; }

        [StringLength(260, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Fotoğraf")]
        public string? PhotoPath { get; set; }

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
