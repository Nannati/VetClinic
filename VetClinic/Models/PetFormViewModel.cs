using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    // What the add/edit pet form sends. It has no OwnerId, so a user can't
    // change who owns a pet by adding a field to the form.
    public class PetFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} is required."), StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} is required."), StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Species")]
        public string Species { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "{0} can be at most {1} characters.")]
        [Display(Name = "Breed")]
        public string? Breed { get; set; }

        // Nullable so that an empty field gives "required" instead of a default value.
        [Required(ErrorMessage = "{0} is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Birth Date")]
        public DateOnly? BirthDate { get; set; }

        [Required(ErrorMessage = "{0} is required.")]
        [Range(0.01, 1000, ErrorMessage = "Weight must be between 0.01 and 1000 kg.")]
        [Display(Name = "Weight (kg)")]
        public decimal? WeightKg { get; set; }

        [Display(Name = "Photo (optional)")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the current photo")]
        public bool RemovePhoto { get; set; }

        // Only used to show the current photo on the edit page.
        public bool HasPhoto { get; set; }

        // Rules the attributes above can't express.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (BirthDate > today)
                yield return new ValidationResult("Birth date can't be in the future.", [nameof(BirthDate)]);
            else if (BirthDate < today.AddYears(-100))
                yield return new ValidationResult("Birth date is too far in the past.", [nameof(BirthDate)]);
        }

        public static PetFormViewModel FromPet(Pet pet) => new()
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            HasPhoto = pet.PhotoPath is not null
        };

        // Call only after validation: BirthDate and WeightKg are filled in by then.
        public Pet ToPet() => new()
        {
            Id = Id,
            Name = Name.Trim(),
            Species = Species.Trim(),
            Breed = Breed?.Trim(),
            BirthDate = BirthDate!.Value,
            WeightKg = WeightKg!.Value
        };
    }
}
