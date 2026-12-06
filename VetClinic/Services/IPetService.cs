using VetClinic.Models;

namespace VetClinic.Services
{
    // Pets of a member. Every method takes the owner's id, so a user can never
    // reach another user's pet, whatever id is typed in the URL.
    public interface IPetService
    {
        Task<List<Pet>> GetPetsAsync(string ownerId);
        Task<Pet?> GetPetAsync(string ownerId, int id);

        // Same as GetPetAsync, plus the vaccination records (for the details page).
        Task<Pet?> GetPetWithVaccinationsAsync(string ownerId, int id);
        Task<ServiceResult> CreatePetAsync(string ownerId, Pet pet, IFormFile? photo);
        Task<ServiceResult> UpdatePetAsync(string ownerId, Pet pet, IFormFile? photo, bool removePhoto);
        Task<ServiceResult> DeletePetAsync(string ownerId, int id);
    }
}
