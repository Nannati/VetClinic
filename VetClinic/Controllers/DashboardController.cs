using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // Start page after logging in. Each role has its own:
    // members see "My Dashboard", vets "Today" and the admin the admin panel.
    [Authorize]
    public class DashboardController(
        UserManager<ApplicationUser> userManager,
        IPetService pets,
        IAppointmentService appointments,
        IVaccinationService vaccinations,
        ICatalogService catalog) : Controller
    {
        // Vaccines due within this many days are shown as a reminder.
        private const int VaccineReminderDays = 30;

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole(Roles.Admin))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            if (User.IsInRole(Roles.Veterinarian))
                return RedirectToAction("Today", "Schedule");
            if (!User.IsInRole(Roles.Member))
                return Forbid();

            var user = await userManager.GetUserAsync(User);
            var all = await appointments.GetOwnerAppointmentsAsync(UserId);
            var now = DateTime.Now;

            // The vaccination service is found by its name, like the service icons.
            var vaccinationService = (await catalog.GetServicesAsync(onlyActive: true))
                .FirstOrDefault(s => s.Name.Contains("vaccin", StringComparison.OrdinalIgnoreCase));

            var model = new MemberDashboardViewModel
            {
                FirstName = user?.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "",
                Pets = await pets.GetPetsAsync(UserId),
                DueVaccinations = await vaccinations.GetDueAsync(UserId, VaccineReminderDays),

                // LINQ on the member's appointments: the next three active ones, and the last finished visit.
                Upcoming = all
                    .Where(a => a.StartTime >= now && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                    .OrderBy(a => a.StartTime)
                    .Take(3)
                    .ToList(),
                PendingCount = all.Count(a => a.Status == AppointmentStatus.Pending && a.StartTime >= now),
                LastVisit = all
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .OrderByDescending(a => a.StartTime)
                    .FirstOrDefault(),

                VaccinationServiceId = vaccinationService?.Id,
                BookedVaccinations = all
                    .Where(a => a.ClinicServiceId == vaccinationService?.Id && a.StartTime >= now
                                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                    .GroupBy(a => a.PetId)
                    .ToDictionary(g => g.Key, g => g.Min(a => a.StartTime))
            };

            return View(model);
        }
    }
}
