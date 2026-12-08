using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetClinic.Api;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    // Public information: no login needed.
    // [ApiController] answers 400 automatically when the query string is invalid.
    [ApiController]
    [Route("api")]
    public class CatalogApiController(
        ICatalogService catalog,
        IVeterinarianService vets,
        IAppointmentService appointments) : ControllerBase
    {
        // GET /api/services
        [HttpGet("services")]
        public async Task<ActionResult<List<ServiceDto>>> GetServices()
        {
            var services = await catalog.GetServicesAsync(onlyActive: true);
            return services.Select(s => s.ToDto()).ToList();
        }

        // GET /api/services/5
        [HttpGet("services/{id:int}")]
        public async Task<ActionResult<ServiceDto>> GetService(int id)
        {
            var service = await catalog.GetServiceAsync(id);
            if (service is null || !service.IsActive)
                return NotFound();
            return service.ToDto();
        }

        // GET /api/vets?serviceId=2&specialtyId=1  (both filters are optional)
        [HttpGet("vets")]
        public async Task<ActionResult<List<VetDto>>> GetVets(int? serviceId, int? specialtyId)
        {
            var list = await vets.SearchAsync(serviceId, specialtyId);
            return list.Select(v => v.ToDto()).ToList();
        }

        // GET /api/vets/available?serviceId=2&date=2026-12-14
        // Vets who offer the service and their free start times that day.
        [HttpGet("vets/available")]
        public async Task<ActionResult<AvailabilityDto>> GetAvailable(
            [BindRequired] int serviceId, [BindRequired] DateOnly date)
        {
            var service = await catalog.GetServiceAsync(serviceId);
            if (service is null || !service.IsActive)
                return NotFound(new ProblemDetails { Title = "Service not found.", Status = 404 });

            var free = await appointments.GetFreeTimesAsync(serviceId, date);
            return new AvailabilityDto(service.Id, service.Name, service.DurationMinutes, date,
                free.Select(v => v.ToDto()).ToArray());
        }
    }
}
