using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class VeterinarianService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        VetPhotoStorage vetPhotos) : IVeterinarianService
    {
        public Task<List<Veterinarian>> GetAllAsync() =>
            VetsWithDetails().OrderBy(v => v.User!.FullName).ToListAsync();

        public Task<Veterinarian?> GetAsync(int id) =>
            VetsWithDetails().FirstOrDefaultAsync(v => v.Id == id);

        public Task<List<Veterinarian>> SearchAsync(int? serviceId, int? specialtyId)
        {
            // Each filter adds a WHERE condition only when it is given.
            var query = VetsWithDetails();
            if (serviceId is not null)
                query = query.Where(v => v.Services.Any(s => s.Id == serviceId));
            if (specialtyId is not null)
                query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId));

            return query.OrderBy(v => v.User!.FullName).ToListAsync();
        }

        public Task<int?> GetIdByUserIdAsync(string userId) =>
            db.Veterinarians
                .Where(v => v.UserId == userId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();

        public async Task<(ServiceResult Result, int VetId)> CreateAsync(
            string email, string password, VeterinarianInput input)
        {
            if (NewSpecialtyError(input) is { } specialtyError)
                return (ServiceResult.Fail(specialtyError), 0);

            if (input.ServiceIds.Count == 0)
                return (ServiceResult.Fail("Select at least one service."), 0);

            if (input.Photo is not null && await vetPhotos.ValidateAsync(input.Photo) is { } photoError)
                return (ServiceResult.Fail(photoError), 0);

            // Two tables are filled (login account + vet profile). If anything fails before
            // CommitAsync, everything is rolled back, so no half-created vet is left behind.
            await using var transaction = await db.Database.BeginTransactionAsync();

            var user = new ApplicationUser
            {
                UserName = email.Trim(),
                Email = email.Trim(),
                EmailConfirmed = true,
                FullName = input.FullName.Trim()
            };

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                return (ServiceResult.Fail(Describe(created)), 0);

            var roleAdded = await userManager.AddToRoleAsync(user, Roles.Veterinarian);
            if (!roleAdded.Succeeded)
                return (ServiceResult.Fail(Describe(roleAdded)), 0);

            var vet = new Veterinarian { UserId = user.Id, Title = input.Title, Bio = input.Bio };
            await SetSpecialtiesAndServicesAsync(vet, input);

            // The photo is saved last, so a failed step above never leaves a stray file.
            if (input.Photo is not null)
                vet.PhotoPath = await vetPhotos.SaveAsync(input.Photo);

            db.Veterinarians.Add(vet);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (ServiceResult.Success(), vet.Id);
        }

        public async Task<ServiceResult> UpdateAsync(int id, VeterinarianInput input)
        {
            if (NewSpecialtyError(input) is { } specialtyError)
                return ServiceResult.Fail(specialtyError);

            if (input.ServiceIds.Count == 0)
                return ServiceResult.Fail("Select at least one service.");

            var vet = await GetAsync(id);
            if (vet is null)
                return ServiceResult.NotFound("Veterinarian not found.");

            if (input.Photo is not null && await vetPhotos.ValidateAsync(input.Photo) is { } photoError)
                return ServiceResult.Fail(photoError);

            // A service can't be taken away while the vet still has upcoming bookings for it.
            var removedIds = vet.Services.Select(s => s.Id).Except(input.ServiceIds).ToList();
            if (removedIds.Count > 0)
            {
                var stillBooked = (await UpcomingAppointmentsAsync(id))
                    .Where(a => removedIds.Contains(a.ClinicServiceId))
                    .Select(a => a.ClinicServiceId)
                    .Distinct()
                    .ToList();
                if (stillBooked.Count > 0)
                {
                    var names = vet.Services.Where(s => stillBooked.Contains(s.Id)).Select(s => s.Name);
                    return ServiceResult.Fail(
                        $"{string.Join(", ", names)} can't be removed: there are upcoming appointments for it. Move or cancel them first.");
                }
            }

            vet.User!.FullName = input.FullName.Trim();
            vet.Title = input.Title;
            vet.Bio = input.Bio;
            await SetSpecialtiesAndServicesAsync(vet, input);

            // A new photo replaces the old one; "remove" just clears it.
            var oldPhoto = vet.PhotoPath;
            if (input.Photo is not null)
                vet.PhotoPath = await vetPhotos.SaveAsync(input.Photo);
            else if (input.RemovePhoto)
                vet.PhotoPath = null;

            await db.SaveChangesAsync();

            // The old file is deleted only after the database change is saved.
            if (oldPhoto is not null && oldPhoto != vet.PhotoPath)
                vetPhotos.Delete(oldPhoto);

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            var vet = await GetAsync(id);
            if (vet is null)
                return ServiceResult.NotFound("Veterinarian not found.");

            if (await db.Appointments.AnyAsync(a => a.VeterinarianId == id))
                return ServiceResult.Fail("This veterinarian has appointments, so they can't be deleted.");

            var user = vet.User!;
            await using var transaction = await db.Database.BeginTransactionAsync();

            // The profile goes first because it points to the login account.
            db.Veterinarians.Remove(vet);
            await db.SaveChangesAsync();

            var deleted = await userManager.DeleteAsync(user);
            if (!deleted.Succeeded)
                return ServiceResult.Fail(Describe(deleted));

            await transaction.CommitAsync();

            if (vet.PhotoPath is not null)
                vetPhotos.Delete(vet.PhotoPath);

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> AddAvailabilityAsync(int vetId, DayOfWeek day, TimeOnly start, TimeOnly end)
        {
            if (!Enum.IsDefined(day))
                return ServiceResult.Fail("Select a valid day.");

            if (end <= start)
                return ServiceResult.Fail("End time must be after start time.");

            if (!await db.Veterinarians.AnyAsync(v => v.Id == vetId))
                return ServiceResult.NotFound("Veterinarian not found.");

            // Single-clinic project: there is one working-hour row per day.
            var clinicDay = await db.ClinicWorkingHours.FirstOrDefaultAsync(h => h.DayOfWeek == day);
            if (clinicDay is null || clinicDay.IsClosed)
                return ServiceResult.Fail($"The clinic is closed on {day}.");

            if (start < clinicDay.OpenTime || end > clinicDay.CloseTime)
                return ServiceResult.Fail(
                    $"Hours must be within the clinic's opening hours ({clinicDay.OpenTime:HH:mm}-{clinicDay.CloseTime:HH:mm}).");

            // Two ranges overlap when each one starts before the other ends.
            var overlaps = await db.VetAvailabilities.AnyAsync(a =>
                a.VeterinarianId == vetId && a.DayOfWeek == day &&
                a.StartTime < end && start < a.EndTime);
            if (overlaps)
                return ServiceResult.Fail("These hours overlap the veterinarian's existing hours.");

            db.VetAvailabilities.Add(new VetAvailability
            {
                VeterinarianId = vetId,
                DayOfWeek = day,
                StartTime = start,
                EndTime = end
            });
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteAvailabilityAsync(int vetId, int availabilityId)
        {
            var availability = await db.VetAvailabilities
                .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == vetId);
            if (availability is null)
                return ServiceResult.NotFound("Availability not found.");

            // Upcoming bookings inside these hours would be left outside the vet's working time.
            var booked = (await UpcomingAppointmentsAsync(vetId)).Count(a =>
                a.StartTime.DayOfWeek == availability.DayOfWeek &&
                TimeOnly.FromDateTime(a.StartTime) < availability.EndTime &&
                availability.StartTime < TimeOnly.FromDateTime(a.EndTime));
            if (booked > 0)
                return ServiceResult.Fail(
                    $"There are {booked} upcoming appointment(s) in these hours. Move or cancel them first.");

            db.VetAvailabilities.Remove(availability);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        // Pending or approved appointments that haven't started yet (the same rule as Cancel).
        private Task<List<Appointment>> UpcomingAppointmentsAsync(int vetId)
        {
            var now = DateTime.Now;
            return db.Appointments
                .Where(a => a.VeterinarianId == vetId && a.StartTime > now &&
                    (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .ToListAsync();
        }

        // AsSplitQuery: one SQL query per list, instead of one very large joined result.
        private IQueryable<Veterinarian> VetsWithDetails() =>
            db.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Specialties)
                .Include(v => v.Services)
                .Include(v => v.Availabilities)
                .AsSplitQuery();

        // Replaces the many-to-many links. EF Core works out which rows to add or remove.
        private async Task SetSpecialtiesAndServicesAsync(Veterinarian vet, VeterinarianInput input)
        {
            vet.Specialties = await db.Specialties.Where(s => input.SpecialtyIds.Contains(s.Id)).ToListAsync();

            // New specialties typed in the form: "Cardiology, Eye care" -> two specialties.
            // A name that already exists is reused instead of being added twice.
            var newNames = (input.NewSpecialties ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var name in newNames)
            {
                var specialty = await db.Specialties.FirstOrDefaultAsync(s => s.Name == name)
                                ?? new Specialty { Name = name };
                if (!vet.Specialties.Contains(specialty))
                    vet.Specialties.Add(specialty);
            }
            vet.Services = await db.ClinicServices.Where(s => input.ServiceIds.Contains(s.Id)).ToListAsync();
        }

        // Each new specialty name must fit in the Name column (100 characters).
        private static string? NewSpecialtyError(VeterinarianInput input) =>
            (input.NewSpecialties ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(n => n.Length > 100)
                ? "A specialty name can be at most 100 characters."
                : null;

        // The common Identity errors get a clearer message.
        private static string Describe(IdentityResult result) =>
            string.Join(" ", result.Errors.Select(e => e.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "An account with this email already exists.",
                "InvalidUserName" or "InvalidEmail" => "The email address contains invalid characters.",
                _ => e.Description
            }).Distinct());
    }
}
