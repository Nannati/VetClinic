using VetClinic.Api;
using VetClinic.Models;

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

        // Pets with a vaccine dose due in the next 30 days.
        public int VaccinesDueSoonCount { get; set; }

        // Appointments per service this month (the same report as GET /api/reports/services).
        public ServiceReportDto? MonthReport { get; set; }

        // The next requests waiting for approval, and today's appointments of all vets.
        public List<Appointment> Pending { get; set; } = [];
        public List<Appointment> Today { get; set; } = [];
    }
}
