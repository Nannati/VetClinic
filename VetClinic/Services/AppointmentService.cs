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
                .Include(v => v.Specialties)   // shown under the vet's name on the booking page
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

                result.Add(new VetFreeTimes(vet.Id, FullVetName(vet), times.Distinct().Order().ToList()) { Vet = vet });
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
                    return (ServiceResult.NotFound("Pet not found."), 0);

                var service = await db.ClinicServices.FirstOrDefaultAsync(x => x.Id == request.ClinicServiceId && x.IsActive);
                if (service is null)
                    return (ServiceResult.NotFound("Service not found."), 0);

                var vet = await db.Veterinarians
                    .Include(v => v.Services)
                    .Include(v => v.Availabilities)
                    .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId);
                if (vet is null)
                    return (ServiceResult.NotFound("Veterinarian not found."), 0);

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
        // ignoreId: when an appointment is moved, it must not clash with itself.
        private async Task<string?> CheckTimeAsync(
            Veterinarian vet, ClinicService service, Pet pet, DateTime start, DateTime end, int? ignoreId = null)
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
                && a.Id != ignoreId
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && a.StartTime < end && start < a.EndTime);
            if (vetBusy)
                return "The veterinarian already has an appointment at this time.";

            var petBusy = await db.Appointments.AnyAsync(a =>
                a.PetId == pet.Id
                && a.Id != ignoreId
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                && a.StartTime < end && start < a.EndTime);
            if (petBusy)
                return $"{pet.Name} already has an appointment at this time.";

            // One upcoming booking per pet and service: stops the same request being sent
            // again and again (e.g. three "General Exam" slots in a row) and blocking the vet's day.
            var sameService = await db.Appointments
                .Where(a => a.PetId == pet.Id
                            && a.ClinicServiceId == service.Id
                            && a.Id != ignoreId
                            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                            && a.EndTime > DateTime.Now)
                .OrderBy(a => a.StartTime)
                .Select(a => (DateTime?)a.StartTime)
                .FirstOrDefaultAsync();
            if (sameService is not null)
                return $"{pet.Name} already has a {service.Name} appointment on {sameService:d MMM yyyy, HH:mm}. " +
                       "Change or cancel that one instead of booking again.";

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
                return ServiceResult.NotFound("Appointment not found.");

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

        // ---------- Vets and admin ----------

        public Task<List<Appointment>> GetStaffAppointmentsAsync(int? vetId, AppointmentStatus? status, DateOnly? date)
        {
            // The query is built step by step; EF Core sends it to the database only at ToListAsync.
            var query = StaffAppointments(vetId);

            if (status is not null)
                query = query.Where(a => a.Status == status);

            if (date is DateOnly day)
            {
                var from = day.ToDateTime(TimeOnly.MinValue);
                var to = from.AddDays(1);
                query = query.Where(a => a.StartTime >= from && a.StartTime < to);
            }

            return query.OrderByDescending(a => a.StartTime).ToListAsync();
        }

        public Task<Appointment?> GetStaffAppointmentAsync(int? vetId, int id) =>
            StaffAppointments(vetId).FirstOrDefaultAsync(a => a.Id == id);

        public async Task<ServiceResult> ApproveAsync(int? vetId, int id)
        {
            var appointment = await FindForStaffAsync(vetId, id);
            if (appointment is null)
                return ServiceResult.NotFound("Appointment not found.");

            if (appointment.Status != AppointmentStatus.Pending)
                return ServiceResult.Fail("Only pending appointments can be approved.");

            if (appointment.StartTime <= DateTime.Now)
                return ServiceResult.Fail("This appointment's time has already passed.");

            appointment.Status = AppointmentStatus.Approved;
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> RejectAsync(int? vetId, int id, string? reason)
        {
            var appointment = await FindForStaffAsync(vetId, id);
            if (appointment is null)
                return ServiceResult.NotFound("Appointment not found.");

            if (!CanReject(appointment))
                return ServiceResult.Fail("Only upcoming pending or approved appointments can be rejected.");

            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason))
                return ServiceResult.Fail("Write a reason, so the pet owner knows why.");
            if (reason.Length > 500)
                return ServiceResult.Fail("The reason can be at most 500 characters.");

            // Rejected appointments no longer block the time, so it becomes free for others.
            appointment.Status = AppointmentStatus.Rejected;
            appointment.RejectionReason = reason;
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> CompleteAsync(int vetId, int id, ExaminationNote note)
        {
            var appointment = await FindForStaffAsync(vetId, id);
            if (appointment is null)
                return ServiceResult.NotFound("Appointment not found.");

            if (!CanComplete(appointment))
                return ServiceResult.Fail("Only approved appointments that have already started can be completed.");

            var error = CheckNote(note);
            if (error is not null)
                return ServiceResult.Fail(error);

            // Status and note are saved together (one SaveChanges = one transaction).
            appointment.Status = AppointmentStatus.Completed;
            db.ExaminationNotes.Add(new ExaminationNote
            {
                AppointmentId = appointment.Id,
                Diagnosis = note.Diagnosis.Trim(),
                Treatment = Clean(note.Treatment),
                Notes = Clean(note.Notes),
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> UpdateNoteAsync(int vetId, int id, ExaminationNote note)
        {
            var existing = await db.ExaminationNotes
                .FirstOrDefaultAsync(n => n.AppointmentId == id && n.Appointment!.VeterinarianId == vetId);
            if (existing is null)
                return ServiceResult.NotFound("Examination note not found.");

            var error = CheckNote(note);
            if (error is not null)
                return ServiceResult.Fail(error);

            existing.Diagnosis = note.Diagnosis.Trim();
            existing.Treatment = Clean(note.Treatment);
            existing.Notes = Clean(note.Notes);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            var appointment = await db.Appointments.FindAsync(id);
            if (appointment is null)
                return ServiceResult.NotFound("Appointment not found.");

            // Approved and completed appointments are the clinic's records, so they stay.
            if (!CanDelete(appointment))
                return ServiceResult.Fail("Only rejected, cancelled or expired appointments can be deleted.");

            db.Appointments.Remove(appointment);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        // Used by the pages to show only the buttons that would work.
        public async Task<ServiceResult> UpdateAsync(int id, AppointmentChange change)
        {
            var s = change.StartTime;
            var start = new DateTime(s.Year, s.Month, s.Day, s.Hour, s.Minute, 0);

            try
            {
                // Same protection as BookAsync against two changes at the same moment.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var appointment = await db.Appointments
                    .Include(a => a.Pet)
                    .Include(a => a.ClinicService)
                    .FirstOrDefaultAsync(a => a.Id == id);
                if (appointment is null)
                    return ServiceResult.NotFound("Appointment not found.");

                if (!CanEdit(appointment))
                    return ServiceResult.Fail("Only upcoming pending or approved appointments can be changed.");

                var vet = await db.Veterinarians
                    .Include(v => v.Services)
                    .Include(v => v.Availabilities)
                    .FirstOrDefaultAsync(v => v.Id == change.VeterinarianId);
                if (vet is null)
                    return ServiceResult.NotFound("Veterinarian not found.");

                // The duration copied at booking time is kept, so the visit stays as long as it was booked.
                var end = start.AddMinutes(appointment.DurationMinutes);
                var error = await CheckTimeAsync(vet, appointment.ClinicService!, appointment.Pet!, start, end, ignoreId: id);
                if (error is not null)
                    return ServiceResult.Fail(error);

                appointment.VeterinarianId = vet.Id;
                appointment.StartTime = start;
                appointment.EndTime = end;
                appointment.OwnerNote = Clean(change.OwnerNote);

                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return ServiceResult.Success();
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                return ServiceResult.Fail("Someone else was booking at the same moment. Please try again.");
            }
        }

        // Only appointments that haven't happened yet and are still active can be moved.
        public static bool CanEdit(Appointment a) => CanCancel(a);

        public static bool CanApprove(Appointment a) =>
            a.Status == AppointmentStatus.Pending && a.StartTime > DateTime.Now;

        public static bool CanReject(Appointment a) => CanCancel(a);

        public static bool CanComplete(Appointment a) =>
            a.Status == AppointmentStatus.Approved && a.StartTime <= DateTime.Now;

        public static bool CanDelete(Appointment a) =>
            a.Status is AppointmentStatus.Rejected or AppointmentStatus.Cancelled or AppointmentStatus.Expired;

        public Task<int> ExpireOldRequestsAsync()
        {
            var now = DateTime.Now;

            // One UPDATE in the database (no loading into memory):
            // UPDATE Appointments SET Status = 'Expired' WHERE Status = 'Pending' AND StartTime <= now
            return db.Appointments
                .Where(a => a.Status == AppointmentStatus.Pending && a.StartTime <= now)
                .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, AppointmentStatus.Expired));
        }

        public static string FullVetName(Veterinarian vet) =>
            $"{vet.Title} {vet.User?.FullName}".Trim();

        // ---------- Helpers ----------

        // Appointments of this owner's pets, with the data the pages show.
        private IQueryable<Appointment> OwnerAppointments(string ownerId) =>
            db.Appointments
                .Include(a => a.Pet)
                .Include(a => a.ClinicService)
                .Include(a => a.Veterinarian!.User)
                .Include(a => a.ExaminationNote)
                .Where(a => a.Pet!.OwnerId == ownerId);

        // Appointments a vet (or, with null, the admin) may see, with everything the pages show.
        private IQueryable<Appointment> StaffAppointments(int? vetId) =>
            db.Appointments
                .Include(a => a.Pet!.Owner)
                .Include(a => a.ClinicService)
                .Include(a => a.Veterinarian!.User)
                .Include(a => a.ExaminationNote)
                .Where(a => vetId == null || a.VeterinarianId == vetId);

        private Task<Appointment?> FindForStaffAsync(int? vetId, int id) =>
            db.Appointments.FirstOrDefaultAsync(a => a.Id == id && (vetId == null || a.VeterinarianId == vetId));

        private static string? CheckNote(ExaminationNote note)
        {
            if (string.IsNullOrWhiteSpace(note.Diagnosis))
                return "Diagnosis is required.";
            if (note.Diagnosis.Trim().Length > 500 || note.Treatment?.Length > 1000 || note.Notes?.Length > 2000)
                return "The note is too long.";
            return null;
        }

        private static string? Clean(string? text) =>
            string.IsNullOrWhiteSpace(text) ? null : text.Trim();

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
