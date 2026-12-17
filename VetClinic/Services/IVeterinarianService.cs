using VetClinic.Models;

namespace VetClinic.Services
{
    // The vet details an admin can create or edit.
    public record VeterinarianInput(
        string FullName,
        string? Title,
        string? Bio,
        List<int> SpecialtyIds,
        List<int> ServiceIds,
        IFormFile? Photo = null,       // a new profile photo (optional)
        bool RemovePhoto = false,      // Edit only: remove the current photo
        string? NewSpecialties = null); // new specialty names, comma-separated

    public interface IVeterinarianService
    {
        Task<List<Veterinarian>> GetAllAsync();
        Task<Veterinarian?> GetAsync(int id);

        // Vets filtered by a service they offer and/or a specialty (null = no filter).
        Task<List<Veterinarian>> SearchAsync(int? serviceId, int? specialtyId);

        // The vet profile of a login account, or null if the account is not a vet.
        Task<int?> GetIdByUserIdAsync(string userId);

        // VetId is only meaningful when Result.Succeeded is true.
        Task<(ServiceResult Result, int VetId)> CreateAsync(string email, string password, VeterinarianInput input);
        Task<ServiceResult> UpdateAsync(int id, VeterinarianInput input);
        Task<ServiceResult> DeleteAsync(int id);

        Task<ServiceResult> AddAvailabilityAsync(int vetId, DayOfWeek day, TimeOnly start, TimeOnly end);
        Task<ServiceResult> DeleteAvailabilityAsync(int vetId, int availabilityId);
    }
}
