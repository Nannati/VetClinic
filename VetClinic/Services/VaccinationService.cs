using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class VaccinationService(ApplicationDbContext db) : IVaccinationService
    {
        // A record is found only if its pet belongs to this owner.
        public Task<Vaccination?> GetAsync(string ownerId, int id) =>
            db.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == ownerId);

        public async Task<ServiceResult> CreateAsync(string ownerId, Vaccination vaccination)
        {
            var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == vaccination.PetId && p.OwnerId == ownerId);
            if (pet is null)
                return ServiceResult.NotFound("Pet not found.");

            var error = CheckDates(pet, vaccination);
            if (error is not null)
                return ServiceResult.Fail(error);

            db.Vaccinations.Add(vaccination);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> UpdateAsync(string ownerId, Vaccination vaccination)
        {
            var existing = await GetAsync(ownerId, vaccination.Id);
            if (existing is null)
                return ServiceResult.NotFound("Vaccination record not found.");

            var error = CheckDates(existing.Pet!, vaccination);
            if (error is not null)
                return ServiceResult.Fail(error);

            // The pet can't be changed: a record always stays with its pet.
            existing.VaccineName = vaccination.VaccineName;
            existing.DateGiven = vaccination.DateGiven;
            existing.NextDoseDate = vaccination.NextDoseDate;
            existing.Notes = vaccination.Notes;

            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteAsync(string ownerId, int id)
        {
            var vaccination = await GetAsync(ownerId, id);
            if (vaccination is null)
                return ServiceResult.NotFound("Vaccination record not found.");

            db.Vaccinations.Remove(vaccination);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public Task<List<Vaccination>> GetDueAsync(string ownerId, int withinDays)
        {
            var limit = DateOnly.FromDateTime(DateTime.Today).AddDays(withinDays);
            return db.Vaccinations
                .Include(v => v.Pet)
                .Where(v => v.Pet!.OwnerId == ownerId && v.NextDoseDate != null && v.NextDoseDate <= limit)
                // Once a newer dose of the same vaccine is recorded, the old reminder is done.
                .Where(v => !db.Vaccinations.Any(o => o.PetId == v.PetId
                                                      && o.VaccineName == v.VaccineName
                                                      && o.DateGiven > v.DateGiven))
                .OrderBy(v => v.NextDoseDate)
                .ToListAsync();
        }

        // Date rules. They are here (not only in the form) so the API and MCP tools follow them too.
        private static string? CheckDates(Pet pet, Vaccination vaccination)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            if (vaccination.DateGiven > today)
                return "The date given can't be in the future.";

            if (vaccination.DateGiven < pet.BirthDate)
                return $"The date given can't be before {pet.Name}'s birth date.";

            if (vaccination.NextDoseDate <= vaccination.DateGiven)
                return "The next dose date must be after the date given.";

            return null;
        }
    }
}
