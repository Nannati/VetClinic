namespace VetClinic.Models
{
    // The vet's start page: today's timeline, requests waiting for approval and a few counts.
    public class VetTodayViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public List<Appointment> Today { get; set; } = [];
        public List<Appointment> WaitingForApproval { get; set; } = [];
        public int ThisWeekCount { get; set; }
    }
}
