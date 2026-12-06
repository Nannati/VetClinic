using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    // Booking rules. The MVC pages, the REST API and the MCP tools all book
    // through this class, so the rules are written only once.
    public class AppointmentService(ApplicationDbContext db) : IAppointmentService
    {
        // Free times are offered every 15 minutes (09:00, 09:15, 09:30...).
        public const int SlotStepMinutes = 15;

        // How far ahead a member can book.
        public const int MaxDaysAhead = 90;

        public async Task<List<VetFreeTimes>> GetFreeTimesAsync(int serviceId, DateOnly date)
        {
            var result = new List<VetFreeTimes>();

            var service = await db.ClinicServices.FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
            if (service is null || !IsWithinBookingRange(date))
                return result;

            var clinicDay = await GetOpenClinicDayAsync(date.DayOfWeek);
            if (clinicDay is null)
                return result; // the clinic is closed that day

            // Vets who offer this service, with their working hours for that weekday only.
            var vets = await db.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek))
                .Where(v => v.Services.Any(s => s.Id == serviceId))
                .OrderBy(v => v.User!.FullName)
                .ToListAsync();

            // Appointments that already take time that day (pending ones too,
            // so two members can't ask for the same time).
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            var busy = await db.Appointments
                .Where(a => (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                            && a.StartTime < dayEnd && a.EndTime > dayStart)
                .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
                .ToListAsync();

            var now = DateTime.Now;
            foreach (var vet in vets)
            {
                var times = new List<DateTime>();
                foreach (var window in vet.Availabilities)
                {
                    // The vet's hours, cut to the clinic's opening hours.
                    var from = date.ToDateTime(Later(window.StartTime, clinicDay.OpenTime));
                    var until = date.ToDateTime(Earlier(window.EndTime, clinicDay.CloseTime));

                    // Try every start time; the whole service must fit before "until".
                    for (var start = from; start.AddMinutes(service.DurationMinutes) <= until; start = start.AddMinutes(SlotStepMinutes))
                    {
                        var end = start.AddMinutes(service.DurationMinutes);
                        var taken = busy.Any(b => b.VeterinarianId == vet.Id && b.StartTime < end && start < b.EndTime);
                        if (start > now && !taken)
                            times.Add(start);
                    }
                }

                result.Add(new VetFreeTimes(vet.Id, FullVetName(vet), times.Distinct().Order().ToList()));
            }

            return result;
        }

        public async Task<(ServiceResult Result, int AppointmentId)> BookAsync(string ownerId, BookingRequest request)
        {
            // Seconds are dropped: 09:30:45 becomes 09:30.
            var s = request.StartTime;
            var start = new DateTime(s.Year, s.Month, s.Day, s.Hour, s.Minute, 0);

            try
            {
                // "Serializable" stops two people from booking the same time at the same moment:
                // the second one has to wait until the first one is saved, and then sees it.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == ownerId);
                if (pet is null)
                    return Fail("Pet not found.");

                var service = await db.ClinicServices.FirstOrDefaultAsync(x => x.Id == request.ClinicServiceId && x.IsActive);
                if (service is null)
                    return Fail("Service not found.");

                var vet = await db.Veterinarians
                    .Include(v => v.Services)
                    .Include(v => v.Availabilities)
                    .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId);
                if (vet is null)
                    return Fail("Veterinarian not found.");

                var end = start.AddMinutes(service.DurationMinutes);
                var error = await CheckTimeAsync(vet, service, pet, start, end);
                if (error is not null)
                    return Fail(error);

                // Price and duration are copied, so later changes to the service
                // don't change this appointment.
                var appointment = new Appointment
                {
                    PetId = pet.Id,
                    VeterinarianId = vet.Id,
                    ClinicServiceId = service.Id,
                    StartTime = start,
                    EndTime = end,
                    DurationMinutes = service.DurationMinutes,
                    Price = service.Price,
                    Status = AppointmentStatus.Pending,
                    OwnerNote = string.IsNullOrWhiteSpace(request.OwnerNote) ? null : request.OwnerNote.Trim(),
                    CreatedAt = DateTime.Now
                };
                db.Appointments.Add(appointment);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return (ServiceResult.Success(), appointment.Id);
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                // SQL Server stopped one of two bookings made at the same moment.
                return Fail("Someone else was booking at the same moment. Please try again.");
            }
        }

        // Every booking rule, in order. Returns an error message, or null when the time is fine.
        private async Task<string?> CheckTimeAsync(Veterinarian vet, ClinicService service, Pet pet, DateTime start, DateTime end)
        {
            if (!vet.Services.Any(x => x.Id == service.Id))
                return "This veterinarian does not offer this service.";

            if (start <= DateTime.Now)
                return "You can't book a time in the past.";

            if (!IsWithinBookingRange(DateOnly.FromDateTime(start)))
                return $"Appointments can be booked at most {MaxDaysAhead} days ahead.";

            if (end.Date != start.Date)
                return "The appointment must end on the same day.";

            var startTime = TimeOnly.FromDateTime(start);
            var endTime = TimeOnly.FromDateTime(end);

            var clinicDay = await GetOpenClinicDayAsync(start.DayOfWeek);
            if (clinicDay is null)
                return "The clinic is closed on that day.";

            if (startTime < clinicDay.OpenTime || endTime > clinicDay.CloseTime)
                return $"The clinic is open {clinicDay.OpenTime:HH:mm}-{clinicDay.CloseTime:HH:mm} on that day. The whole service must fit in these hours.";

            var vetWorks = vet.Availabilities.Any(a =>
                a.DayOfWeek == start.DayOfWeek && a.StartTime <= startTime && endTime <= a.EndTime);
            if (!vetWorks)
                return "The veterinarian is not working at this time.";

            // Two time ranges overlap when each one starts before the other one ends.
            var vetBusy = await db.Appointments.AnyAsync(a =>
                a.VeterinarianId == vet.Id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && a.StartTime < end && start < a.EndTime);
            if (vetBusy)
                return "The veterinarian already has an appointment at this time.";

            var petBusy = await db.Appointments.AnyAsync(a =>
                a.PetId == pet.Id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && a.StartTime < end && start < a.EndTime);
            if (petBusy)
                return $"{pet.Name} already has an appointment at this time.";

            return null;
        }

        public Task<List<Appointment>> GetOwnerAppointmentsAsync(string ownerId) =>
            OwnerAppointments(ownerId)
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();

        public Task<Appointment?> GetOwnerAppointmentAsync(string ownerId, int id) =>
            OwnerAppointments(ownerId).FirstOrDefaultAsync(a => a.Id == id);

        public async Task<ServiceResult> CancelAsync(string ownerId, int id)
        {
            var appointment = await db.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == ownerId);
            if (appointment is null)
                return ServiceResult.Fail("Appointment not found.");

            if (!CanCancel(appointment))
                return ServiceResult.Fail("Only upcoming pending or approved appointments can be cancelled.");

            // The row is kept (as "Cancelled") so the clinic keeps its history.
            appointment.Status = AppointmentStatus.Cancelled;
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        // Used by the pages too, to show the Cancel button only when it would work.
        public static bool CanCancel(Appointment a) =>
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
            && a.StartTime > DateTime.Now;

        public static string FullVetName(Veterinarian vet) =>
            $"{vet.Title} {vet.User?.FullName}".Trim();

        // ---------- Helpers ----------

        // Appointments of this owner's pets, with the data the pages show.
        private IQueryable<Appointment> OwnerAppointments(string ownerId) =>
            db.Appointments
                .Include(a => a.Pet)
                .Include(a => a.ClinicService)
                .Include(a => a.Veterinarian!.User)
                .Where(a => a.Pet!.OwnerId == ownerId);

        private Task<ClinicWorkingHour?> GetOpenClinicDayAsync(DayOfWeek day) =>
            db.ClinicWorkingHours.FirstOrDefaultAsync(h => h.DayOfWeek == day && !h.IsClosed);

        private static bool IsWithinBookingRange(DateOnly date)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return date >= today && date <= today.AddDays(MaxDaysAhead);
        }

        private static TimeOnly Later(TimeOnly a, TimeOnly b) => a > b ? a : b;
        private static TimeOnly Earlier(TimeOnly a, TimeOnly b) => a < b ? a : b;

        private static (ServiceResult, int) Fail(string error) => (ServiceResult.Fail(error), 0);

        // SQL Server error 1205 means "deadlock": it cancelled this request to let another one finish.
        private static bool IsDeadlock(Exception? ex)
        {
            for (; ex is not null; ex = ex.InnerException)
            {
                if (ex is SqlException { Number: 1205 })
                    return true;
            }
            return false;
        }
    }
}
