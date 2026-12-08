using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class CatalogService(ApplicationDbContext db) : ICatalogService
    {
        // ---------- Clinic services ----------

        public Task<List<ClinicService>> GetServicesAsync(bool onlyActive = false) =>
            db.ClinicServices
                .Where(s => !onlyActive || s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

        public Task<ClinicService?> GetServiceAsync(int id) =>
            db.ClinicServices.FirstOrDefaultAsync(s => s.Id == id);

        public async Task<ServiceResult> CreateServiceAsync(ClinicService service)
        {
            service.Name = service.Name.Trim();
            if (await ServiceNameExistsAsync(service.Name, exceptId: null))
                return ServiceResult.Fail("A service with this name already exists.");

            db.ClinicServices.Add(service);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> UpdateServiceAsync(ClinicService service)
        {
            var existing = await db.ClinicServices.FindAsync(service.Id);
            if (existing is null)
                return ServiceResult.NotFound("Service not found.");

            if (await ServiceNameExistsAsync(service.Name, exceptId: service.Id))
                return ServiceResult.Fail("A service with this name already exists.");

            // Copy only the editable fields. Past appointments keep their own
            // saved price and duration, so changing them here is safe.
            existing.Name = service.Name.Trim();
            existing.Description = service.Description;
            existing.DurationMinutes = service.DurationMinutes;
            existing.Price = service.Price;
            existing.IsActive = service.IsActive;

            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteServiceAsync(int id)
        {
            var service = await db.ClinicServices.FindAsync(id);
            if (service is null)
                return ServiceResult.NotFound("Service not found.");

            // Appointments reference the service, so deleting it would break their history.
            if (await db.Appointments.AnyAsync(a => a.ClinicServiceId == id))
                return ServiceResult.Fail("This service has appointments, so it can't be deleted. You can make it inactive instead.");

            db.ClinicServices.Remove(service);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        private Task<bool> ServiceNameExistsAsync(string name, int? exceptId) =>
            db.ClinicServices.AnyAsync(s => s.Name == name.Trim() && s.Id != exceptId);

        // ---------- Specialties ----------

        public Task<List<Specialty>> GetSpecialtiesAsync() =>
            db.Specialties
                .Include(s => s.Veterinarians)
                .OrderBy(s => s.Name)
                .ToListAsync();

        public Task<Specialty?> GetSpecialtyAsync(int id) =>
            db.Specialties.FirstOrDefaultAsync(s => s.Id == id);

        public async Task<ServiceResult> CreateSpecialtyAsync(Specialty specialty)
        {
            specialty.Name = specialty.Name.Trim();
            if (await SpecialtyNameExistsAsync(specialty.Name, exceptId: null))
                return ServiceResult.Fail("A specialty with this name already exists.");

            db.Specialties.Add(specialty);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> UpdateSpecialtyAsync(Specialty specialty)
        {
            var existing = await db.Specialties.FindAsync(specialty.Id);
            if (existing is null)
                return ServiceResult.NotFound("Specialty not found.");

            if (await SpecialtyNameExistsAsync(specialty.Name, exceptId: specialty.Id))
                return ServiceResult.Fail("A specialty with this name already exists.");

            existing.Name = specialty.Name.Trim();
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteSpecialtyAsync(int id)
        {
            var specialty = await db.Specialties.FindAsync(id);
            if (specialty is null)
                return ServiceResult.NotFound("Specialty not found.");

            // Removing a specialty only removes the vet-specialty links; vets stay.
            db.Specialties.Remove(specialty);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        private Task<bool> SpecialtyNameExistsAsync(string name, int? exceptId) =>
            db.Specialties.AnyAsync(s => s.Name == name.Trim() && s.Id != exceptId);
    }
}
