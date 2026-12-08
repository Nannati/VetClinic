using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class PetService(ApplicationDbContext db, IPhotoStorage photos) : IPetService
    {
        public Task<List<Pet>> GetPetsAsync(string ownerId) =>
            db.Pets
                .Where(p => p.OwnerId == ownerId)
                .OrderBy(p => p.Name)
                .ToListAsync();

        // The pet must match the id AND the owner. Someone else's pet returns null,
        // exactly like a pet that does not exist.
        public Task<Pet?> GetPetAsync(string ownerId, int id) =>
            db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);

        public Task<Pet?> GetPetWithVaccinationsAsync(string ownerId, int id) =>
            db.Pets
                .Include(p => p.Vaccinations.OrderByDescending(v => v.DateGiven))
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);

        public async Task<ServiceResult> CreatePetAsync(string ownerId, Pet pet, IFormFile? photo)
        {
            if (photo is not null)
            {
                var error = await photos.ValidateAsync(photo);
                if (error is not null)
                    return ServiceResult.Fail(error);

                pet.PhotoPath = await photos.SaveAsync(photo);
            }

            // The owner is always the logged-in user; it never comes from the form.
            pet.OwnerId = ownerId;
            db.Pets.Add(pet);
            await db.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> UpdatePetAsync(string ownerId, Pet pet, IFormFile? photo, bool removePhoto)
        {
            var existing = await GetPetAsync(ownerId, pet.Id);
            if (existing is null)
                return ServiceResult.NotFound("Pet not found.");

            if (photo is not null)
            {
                var error = await photos.ValidateAsync(photo);
                if (error is not null)
                    return ServiceResult.Fail(error);
            }

            var oldPhoto = existing.PhotoPath;

            existing.Name = pet.Name;
            existing.Species = pet.Species;
            existing.Breed = pet.Breed;
            existing.BirthDate = pet.BirthDate;
            existing.WeightKg = pet.WeightKg;

            // A new photo replaces the old one. Without one, the old photo stays
            // unless the owner asked to remove it.
            if (photo is not null)
                existing.PhotoPath = await photos.SaveAsync(photo);
            else if (removePhoto)
                existing.PhotoPath = null;

            await db.SaveChangesAsync();

            // Delete the old file last, so it is kept if saving fails.
            if (oldPhoto is not null && oldPhoto != existing.PhotoPath)
                photos.Delete(oldPhoto);

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeletePetAsync(string ownerId, int id)
        {
            var pet = await GetPetAsync(ownerId, id);
            if (pet is null)
                return ServiceResult.NotFound("Pet not found.");

            // Appointments are the clinic's history, so a pet that has any is kept.
            if (await db.Appointments.AnyAsync(a => a.PetId == id))
                return ServiceResult.Fail("This pet has appointments, so it can't be deleted.");

            // The pet's vaccination records are deleted with it (cascade).
            db.Pets.Remove(pet);
            await db.SaveChangesAsync();

            if (pet.PhotoPath is not null)
                photos.Delete(pet.PhotoPath);

            return ServiceResult.Success();
        }
    }
}
