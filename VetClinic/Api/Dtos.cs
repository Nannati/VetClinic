using System.ComponentModel.DataAnnotations;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Api
{
    // DTOs (Data Transfer Objects): the exact shape of the JSON the API sends and receives.
    // They are separate from the database models, so private fields (like the owner's
    // user id or password hash) are never sent, and the database can change without
    // breaking API clients. The MCP tools return the same DTOs.

    public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price);

    public record VetDto(int Id, string Name, string? Bio, string[] Specialties, string[] Services);

    public record VetFreeTimesDto(int VeterinarianId, string VetName, string[] FreeTimes);

    public record AvailabilityDto(int ServiceId, string ServiceName, int DurationMinutes, DateOnly Date, VetFreeTimesDto[] Vets);

    public record PetDto(int Id, string Name, string Species, string? Breed, DateOnly BirthDate, string Age, decimal WeightKg);

    // Status: "Overdue", "DueSoon" (within 30 days), "Upcoming" or "NoNextDose".
    public record VaccinationDto(int Id, string VaccineName, DateOnly DateGiven, DateOnly? NextDoseDate, string Status, string? Notes);

    public record PetVaccinationsDto(int PetId, string PetName, VaccinationDto[] Vaccinations);

    public record ExaminationNoteDto(string Diagnosis, string? Treatment, string? Notes);

    public record AppointmentDto(
        int Id, int PetId, string PetName, int VeterinarianId, string VetName,
        int ServiceId, string ServiceName, DateTime StartTime, DateTime EndTime,
        int DurationMinutes, decimal Price, string Status,
        string? OwnerNote, string? RejectionReason, ExaminationNoteDto? ExaminationNote);

    // The body of POST /api/appointments. [ApiController] checks these attributes
    // and answers 400 automatically when one fails.
    public class CreateAppointmentDto
    {
        [Required, Range(1, int.MaxValue)]
        public int PetId { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int VeterinarianId { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int ServiceId { get; set; }

        // Local clinic time, e.g. "2026-12-14T09:30:00".
        [Required]
        public DateTime? StartTime { get; set; }

        [StringLength(500)]
        public string? Note { get; set; }
    }

    public record ServiceReportRowDto(int ServiceId, string ServiceName, int AppointmentCount, int CompletedCount, decimal Revenue);

    public record ServiceReportDto(DateOnly From, DateOnly To, int TotalAppointments, decimal TotalRevenue, ServiceReportRowDto[] Services);

    // Turns database models into DTOs. Used by the API controllers and the MCP tools.
    public static class DtoMapper
    {
        public static ServiceDto ToDto(this ClinicService s) =>
            new(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price);

        public static VetDto ToDto(this Veterinarian v) =>
            new(v.Id, AppointmentService.FullVetName(v), v.Bio,
                v.Specialties.Select(s => s.Name).Order().ToArray(),
                v.Services.Select(s => s.Name).Order().ToArray());

        public static VetFreeTimesDto ToDto(this VetFreeTimes v) =>
            new(v.VeterinarianId, v.VetName, v.Times.Select(t => t.ToString("HH:mm")).ToArray());

        public static PetDto ToDto(this Pet p) =>
            new(p.Id, p.Name, p.Species, p.Breed, p.BirthDate, p.AgeText, p.WeightKg);

        public static VaccinationDto ToDto(this Vaccination v)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var status = v.NextDoseDate switch
            {
                null => "NoNextDose",
                var d when d < today => "Overdue",
                var d when d <= today.AddDays(30) => "DueSoon",
                _ => "Upcoming"
            };
            return new(v.Id, v.VaccineName, v.DateGiven, v.NextDoseDate, status, v.Notes);
        }

        public static PetVaccinationsDto ToVaccinationsDto(this Pet p) =>
            new(p.Id, p.Name, p.Vaccinations.OrderBy(v => v.NextDoseDate ?? DateOnly.MaxValue).Select(v => v.ToDto()).ToArray());

        public static AppointmentDto ToDto(this Appointment a) =>
            new(a.Id, a.PetId, a.Pet?.Name ?? "", a.VeterinarianId,
                a.Veterinarian is null ? "" : AppointmentService.FullVetName(a.Veterinarian),
                a.ClinicServiceId, a.ClinicService?.Name ?? "", a.StartTime, a.EndTime,
                a.DurationMinutes, a.Price, a.Status.ToString(), a.OwnerNote, a.RejectionReason,
                a.ExaminationNote is null ? null
                    : new ExaminationNoteDto(a.ExaminationNote.Diagnosis, a.ExaminationNote.Treatment, a.ExaminationNote.Notes));
    }
}
