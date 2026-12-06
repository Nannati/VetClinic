using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // What the add/edit vaccination form sends.
    public class VaccinationFormViewModel
    {
        public int Id { get; set; }
        public int PetId { get; set; }

        // Only shown in the page title.
        public string PetName { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} is required."), StringLength(100, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Vaccine Name")]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date Given")]
        public DateOnly? DateGiven { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Next Dose Date (optional)")]
        public DateOnly? NextDoseDate { get; set; }

        [StringLength(500, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Note (optional)")]
        public string? Notes { get; set; }

        public static VaccinationFormViewModel FromVaccination(Vaccination v) => new()
        {
            Id = v.Id,
            PetId = v.PetId,
            PetName = v.Pet?.Name ?? string.Empty,
            VaccineName = v.VaccineName,
            DateGiven = v.DateGiven,
            NextDoseDate = v.NextDoseDate,
            Notes = v.Notes
        };

        // Call only after validation: DateGiven is filled in by then.
        public Vaccination ToVaccination() => new()
        {
            Id = Id,
            PetId = PetId,
            VaccineName = VaccineName.Trim(),
            DateGiven = DateGiven!.Value,
            NextDoseDate = NextDoseDate,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
        };
    }
}
