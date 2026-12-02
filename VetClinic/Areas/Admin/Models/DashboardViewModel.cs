namespace VetClinic.Areas.Admin.Models
{
    // Numbers shown on the admin dashboard cards.
    public class DashboardViewModel
    {
        public int ServiceCount { get; set; }
        public int SpecialtyCount { get; set; }
        public int VeterinarianCount { get; set; }
        public int MemberCount { get; set; }
        public int PetCount { get; set; }
        public int PendingAppointmentCount { get; set; }
        public int TodayAppointmentCount { get; set; }
    }
}
