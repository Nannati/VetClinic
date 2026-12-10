namespace VetClinic.Models
{
    // The member's start page: pets, the next appointments, vaccines that are due and the last visit.
    public class MemberDashboardViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public List<Pet> Pets { get; set; } = [];
        public List<Appointment> Upcoming { get; set; } = [];
        public List<Vaccination> DueVaccinations { get; set; } = [];
        public Appointment? LastVisit { get; set; }
        public int PendingCount { get; set; }
    }
}
