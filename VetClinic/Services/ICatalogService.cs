using VetClinic.Models;

namespace VetClinic.Services
{
    // Clinic services (hizmetler) and vet specialties (uzmanlık alanları).
    // Used by the admin pages now, and later by the REST API and MCP tools.
    public interface ICatalogService
    {
        Task<List<ClinicService>> GetServicesAsync(bool onlyActive = false);
        Task<ClinicService?> GetServiceAsync(int id);
        Task<ServiceResult> CreateServiceAsync(ClinicService service);
        Task<ServiceResult> UpdateServiceAsync(ClinicService service);
        Task<ServiceResult> DeleteServiceAsync(int id);

        Task<List<Specialty>> GetSpecialtiesAsync();
        Task<Specialty?> GetSpecialtyAsync(int id);
        Task<ServiceResult> CreateSpecialtyAsync(Specialty specialty);
        Task<ServiceResult> UpdateSpecialtyAsync(Specialty specialty);
        Task<ServiceResult> DeleteSpecialtyAsync(int id);
    }
}
