using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    // One day of the clinic's opening hours, as typed by the admin.
    public record ClinicDayInput(DayOfWeek Day, TimeOnly Open, TimeOnly Close, bool IsClosed);

    public interface IClinicSettingsService
    {
        Task<Clinic?> GetAsync();
        Task<ServiceResult> UpdateAsync(string name, string? address, string? phone, List<ClinicDayInput> days);
    }

    // The single clinic's contact details and opening hours.
    public class ClinicSettingsService(ApplicationDbContext db) : IClinicSettingsService
    {
        public Task<Clinic?> GetAsync() =>
            db.Clinics.Include(c => c.WorkingHours).FirstOrDefaultAsync();

        public async Task<ServiceResult> UpdateAsync(
            string name, string? address, string? phone, List<ClinicDayInput> days)
        {
            var clinic = await GetAsync();
            if (clinic is null)
                return ServiceResult.NotFound("Clinic not found.");

            // Check every day first, so nothing is changed if one of them is wrong.
            var vetHours = await db.VetAvailabilities.ToListAsync();
            foreach (var day in days)
            {
                if (!Enum.IsDefined(day.Day))
                    return ServiceResult.Fail("Select a valid day.");

                if (!day.IsClosed && day.Close <= day.Open)
                    return ServiceResult.Fail($"{day.Day}: closing time must be after opening time.");

                // Vet hours must always stay inside the clinic's hours.
                var conflict = vetHours.Any(h => h.DayOfWeek == day.Day &&
                    (day.IsClosed || h.StartTime < day.Open || h.EndTime > day.Close));
                if (conflict)
                    return ServiceResult.Fail(
                        $"{day.Day}: a veterinarian works outside these hours. Change their hours first.");
            }

            clinic.Name = name.Trim();
            clinic.Address = address;
            clinic.Phone = phone;

            foreach (var day in days)
            {
                var row = clinic.WorkingHours.FirstOrDefault(h => h.DayOfWeek == day.Day);
                if (row is null)
                {
                    row = new ClinicWorkingHour { DayOfWeek = day.Day };
                    clinic.WorkingHours.Add(row);
                }

                row.OpenTime = day.Open;
                row.CloseTime = day.Close;
                row.IsClosed = day.IsClosed;
            }

            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }
    }
}
