using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // A service the clinic offers (muayene, aşı, kısırlaştırma, diş temizliği...).
    public class ClinicService
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dakika)")]
        public int DurationMinutes { get; set; }

        [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
        [Display(Name = "Ücret (₺)")]
        public decimal Price { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        // Vets who can perform this service (many-to-many).
        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    }
}
