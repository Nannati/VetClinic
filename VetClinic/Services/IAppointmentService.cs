using VetClinic.Models;

namespace VetClinic.Services
{
    // What a member sends to book an appointment.
    public record BookingRequest(int PetId, int VeterinarianId, int ClinicServiceId, DateTime StartTime, string? OwnerNote);

    // What the admin can change on an existing appointment.
    public record AppointmentChange(int VeterinarianId, DateTime StartTime, string? OwnerNote);

    // The free start times of one vet on one day.
    // Vet is the vet itself, for pages that show the vet's photo.
    public record VetFreeTimes(int VeterinarianId, string VetName, List<DateTime> Times)
    {
        public Veterinarian? Vet { get; init; }
    }

    public interface IAppointmentService
    {
        // Free times of every vet who offers the service, on the given day.
        Task<List<VetFreeTimes>> GetFreeTimesAsync(int serviceId, DateOnly date);

        // AppointmentId is only meaningful when Result.Succeeded is true.
        Task<(ServiceResult Result, int AppointmentId)> BookAsync(string ownerId, BookingRequest request);

        Task<List<Appointment>> GetOwnerAppointmentsAsync(string ownerId);
        Task<Appointment?> GetOwnerAppointmentAsync(string ownerId, int id);
        Task<ServiceResult> CancelAsync(string ownerId, int id);

        // ---------- Vets and admin ----------
        // vetId = the logged-in vet's id, so a vet only reaches their own appointments.
        // vetId = null means "all vets" and is only passed by the admin pages.

        Task<List<Appointment>> GetStaffAppointmentsAsync(int? vetId, AppointmentStatus? status, DateOnly? date);
        Task<Appointment?> GetStaffAppointmentAsync(int? vetId, int id);
        Task<ServiceResult> ApproveAsync(int? vetId, int id);
        Task<ServiceResult> RejectAsync(int? vetId, int id, string? reason);

        // Pending requests whose start time has passed become Expired. Returns how many changed.
        Task<int> ExpireOldRequestsAsync();

        // Only the appointment's own vet completes it and writes the examination note.
        Task<ServiceResult> CompleteAsync(int vetId, int id, ExaminationNote note);
        Task<ServiceResult> UpdateNoteAsync(int vetId, int id, ExaminationNote note);

        // Admin only: removes a rejected, cancelled or expired appointment for good.
        Task<ServiceResult> DeleteAsync(int id);

        // Admin only: moves an upcoming appointment to another vet, day or time, or changes
        // the owner's note. The same booking rules are checked as for a new appointment.
        Task<ServiceResult> UpdateAsync(int id, AppointmentChange change);
    }
}
