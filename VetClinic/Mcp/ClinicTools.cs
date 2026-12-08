using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Mcp
{
    // Tools an AI assistant can call through the MCP server at /mcp.
    // They use the same service layer as the website and the REST API, so the same
    // rules apply (working hours, overlapping appointments, owner checks...).
    // The assistant logs in with the user's access token, and every tool only sees
    // that user's own pets and appointments.
    [McpServerToolType]
    public class ClinicTools(
        IHttpContextAccessor http,
        ICatalogService catalog,
        IPetService pets,
        IAppointmentService appointments)
    {
        private const string DateFormat = "yyyy-MM-dd";
        private const string DateTimeFormat = "yyyy-MM-dd HH:mm";

        [McpServerTool(Name = "hizmetler", ReadOnly = true)]
        [Description("Lists the clinic's services with their id, duration in minutes and price. Use the id in the other tools.")]
        public async Task<List<ServiceDto>> Services()
        {
            var list = await catalog.GetServicesAsync(onlyActive: true);
            return list.Select(s => s.ToDto()).ToList();
        }

        [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
        [Description("Lists the logged-in user's own pets.")]
        public async Task<List<PetDto>> MyPets()
        {
            var list = await pets.GetPetsAsync(MemberId());
            return list.Select(p => p.ToDto()).ToList();
        }

        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Free appointment start times for a service on a date, per veterinarian.")]
        public async Task<AvailabilityDto> FreeTimes(
            [Description("Service id from the 'hizmetler' tool.")] int hizmetId,
            [Description("Date as yyyy-MM-dd, e.g. 2026-12-14.")] string tarih)
        {
            var date = ParseDate(tarih);
            var service = await catalog.GetServiceAsync(hizmetId);
            if (service is null || !service.IsActive)
                throw new McpException($"Service {hizmetId} not found. Call 'hizmetler' to see the services.");

            var free = await appointments.GetFreeTimesAsync(hizmetId, date);
            return new AvailabilityDto(service.Id, service.Name, service.DurationMinutes, date,
                free.Select(v => v.ToDto()).ToArray());
        }

        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Vaccination schedule of one of the user's pets: past vaccines and next due dates (Overdue, DueSoon, Upcoming).")]
        public async Task<PetVaccinationsDto> VaccinationSchedule(
            [Description("The pet's name, e.g. Pamuk.")] string hayvanAdi)
        {
            var userId = MemberId();
            var pet = await FindPetAsync(userId, hayvanAdi);
            var withVaccines = await pets.GetPetWithVaccinationsAsync(userId, pet.Id);
            return withVaccines!.ToVaccinationsDto();
        }

        [McpServerTool(Name = "randevu_olustur", Destructive = false, Idempotent = false)]
        [Description("Books an appointment for one of the user's pets. It starts as Pending until the clinic approves it. " +
                     "Call 'uygun_saatler' first to find a free time and the veterinarian id.")]
        public async Task<AppointmentDto> Book(
            [Description("The pet's name.")] string hayvanAdi,
            [Description("Service id from 'hizmetler'.")] int hizmetId,
            [Description("Veterinarian id from 'uygun_saatler'.")] int veterinerId,
            [Description("Start as yyyy-MM-dd HH:mm, e.g. 2026-12-14 09:30.")] string tarihSaat,
            [Description("Optional note for the vet, e.g. symptoms.")] string? not = null)
        {
            var userId = MemberId();
            var pet = await FindPetAsync(userId, hayvanAdi);

            if (!DateTime.TryParseExact(tarihSaat, DateTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
                throw new McpException($"'{tarihSaat}' is not a valid time. Use {DateTimeFormat}.");
            if (not?.Length > 500)
                throw new McpException("The note can be at most 500 characters.");

            var (result, id) = await appointments.BookAsync(userId,
                new BookingRequest(pet.Id, veterinerId, hizmetId, start, not));
            if (!result.Succeeded)
                throw new McpException(result.Error!);

            var created = await appointments.GetOwnerAppointmentAsync(userId, id);
            return created!.ToDto();
        }

        [McpServerTool(Name = "randevularim", ReadOnly = true)]
        [Description("The user's appointments, newest first, with status and the vet's examination note when completed.")]
        public async Task<List<AppointmentDto>> MyAppointments(
            [Description("Only upcoming appointments (default true).")] bool sadeceGelecek = true)
        {
            var list = await appointments.GetOwnerAppointmentsAsync(MemberId());
            IEnumerable<Appointment> query = list;
            if (sadeceGelecek)
                query = query.Where(a => a.StartTime >= DateTime.Now).OrderBy(a => a.StartTime);
            return query.Select(a => a.ToDto()).ToList();
        }

        // The logged-in user's id. Pets and appointments belong to members only.
        private string MemberId()
        {
            var user = http.HttpContext?.User;
            if (user is null || !user.IsInRole(Roles.Member))
                throw new McpException("This tool is only for member (pet owner) accounts.");
            return user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        private async Task<Pet> FindPetAsync(string userId, string name)
        {
            var list = await pets.GetPetsAsync(userId);
            var matches = list.Where(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            return matches.Count switch
            {
                1 => matches[0],
                0 => throw new McpException($"You have no pet named '{name}'. Your pets: " +
                                            (list.Count == 0 ? "none" : string.Join(", ", list.Select(p => p.Name))) + "."),
                _ => throw new McpException($"You have more than one pet named '{name}'. Rename one on the website.")
            };
        }

        private static DateOnly ParseDate(string text)
        {
            if (!DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new McpException($"'{text}' is not a valid date. Use {DateFormat}.");
            return date;
        }
    }
}
