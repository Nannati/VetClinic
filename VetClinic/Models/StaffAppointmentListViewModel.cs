using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinic.Models
{
    // The appointment list for vets and the admin, with its filters.
    public class StaffAppointmentListViewModel
    {
        public List<Appointment> Appointments { get; set; } = [];

        // Filters (empty = show all). They come from the URL, e.g. ?status=Pending&date=2026-12-07
        public AppointmentStatus? Status { get; set; }
        public DateOnly? Date { get; set; }
        public int? VetId { get; set; }

        // Only the admin page filters by vet.
        public List<SelectListItem> Vets { get; set; } = [];
    }
}
