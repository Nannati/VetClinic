using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Services;

namespace VetClinic.Models
{
    // The booking page: step 1 picks pet, service and date; step 2 picks a free time.
    public class BookingViewModel
    {
        [Display(Name = "Pet")]
        public int? PetId { get; set; }

        [Display(Name = "Service")]
        public int? ServiceId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateOnly? Date { get; set; }

        // The chosen time, sent as "vetId|HH:mm", e.g. "2|09:30".
        [Required(ErrorMessage = "Choose a time.")]
        public string? Slot { get; set; }

        [StringLength(500, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Note for the vet (optional)")]
        public string? OwnerNote { get; set; }

        // Filled in by the controller for the page.
        public List<SelectListItem> Pets { get; set; } = [];
        public List<Pet> MyPets { get; set; } = [];   // for the photos on the pet cards

        // Days the clinic is closed, so the day picker can grey them out.
        public HashSet<DayOfWeek> ClosedDays { get; set; } = [];
        public List<ClinicService> Services { get; set; } = [];
        public ClinicService? SelectedService { get; set; }

        // null = nothing searched yet.
        public List<VetFreeTimes>? FreeTimes { get; set; }
    }
}
