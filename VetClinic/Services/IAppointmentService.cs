using VetClinic.Models;

namespace VetClinic.Services
{
    // What a member sends to book an appointment.
    public record BookingRequest(int PetId, int VeterinarianId, int ClinicServiceId, DateTime StartTime, string? OwnerNote);

    // The free start times of one vet on one day.
    public record VetFreeTimes(int VeterinarianId, string VetName, List<DateTime> Times);

    public interface IAppointmentService
    {
        // Free times of every vet who offers the service, on the given day.
        Task<List<VetFreeTimes>> GetFreeTimesAsync(int serviceId, DateOnly date);

        // AppointmentId is only meaningful when Result.Succeeded is true.
        Task<(ServiceResult Result, int AppointmentId)> BookAsync(string ownerId, BookingRequest request);

        Task<List<Appointment>> GetOwnerAppointmentsAsync(string ownerId);
        Task<Appointment?> GetOwnerAppointmentAsync(string ownerId, int id);
        Task<ServiceResult> CancelAsync(string ownerId, int id);
    }
}
