namespace VetClinic.Models
{
    // Everything the home page shows: clinic info, opening hours, services and vets.
    public class HomeViewModel
    {
        public Clinic? Clinic { get; set; }
        public List<ClinicService> Services { get; set; } = [];
        public List<Veterinarian> Veterinarians { get; set; } = [];
    }
}
