using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        public int ClinicServiceId { get; set; }
        public ClinicService? ClinicService { get; set; }

        [Display(Name = "Başlangıç")]
        public DateTime StartTime { get; set; }

        // StartTime + DurationMinutes. Stored so overlap checks are simple queries.
        [Display(Name = "Bitiş")]
        public DateTime EndTime { get; set; }

        // Copied from the service when booking, so later price or duration
        // changes do not alter past appointments.
        [Display(Name = "Süre (dakika)")]
        public int DurationMinutes { get; set; }

        [Display(Name = "Ücret (₺)")]
        public decimal Price { get; set; }

        [Display(Name = "Durum")]
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Sahibin Notu")]
        public string? OwnerNote { get; set; }

        [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Red Nedeni")]
        public string? RejectionReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Filled in by the vet after the appointment is completed.
        public ExaminationNote? ExaminationNote { get; set; }
    }
}
