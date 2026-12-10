using VetClinic.Models;

namespace VetClinic.Services
{
    // Vaccination records of a member's pets. Like IPetService, every method
    // takes the owner's id, so other users' records can't be reached.
    public interface IVaccinationService
    {
        Task<Vaccination?> GetAsync(string ownerId, int id);
        Task<ServiceResult> CreateAsync(string ownerId, Vaccination vaccination);
        Task<ServiceResult> UpdateAsync(string ownerId, Vaccination vaccination);
        Task<ServiceResult> DeleteAsync(string ownerId, int id);

        // Next doses of the owner's pets that are overdue or due within the given number of days.
        Task<List<Vaccination>> GetDueAsync(string ownerId, int withinDays);
    }
}
