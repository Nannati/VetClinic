using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Areas.Admin.Models;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]   // only the Admin role can open any page here
    public class DashboardController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IReportService reports,
        IAppointmentService appointments) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var now = DateTime.Now;
            var dateToday = DateOnly.FromDateTime(today);
            var in30Days = dateToday.AddDays(30);

            var model = new DashboardViewModel
            {
                ServiceCount = await db.ClinicServices.CountAsync(),
                SpecialtyCount = await db.Specialties.CountAsync(),
                VeterinarianCount = await db.Veterinarians.CountAsync(),
                MemberCount = (await userManager.GetUsersInRoleAsync(Roles.Member)).Count,
                PetCount = await db.Pets.CountAsync(),
                PendingAppointmentCount = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                // Same statuses as the "Today at the clinic" list below (cancelled, rejected and expired are left out).
                TodayAppointmentCount = await db.Appointments.CountAsync(a => a.StartTime >= today && a.StartTime < tomorrow
                    && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)),
                // Distinct: a pet with two vaccines due still counts once.
                VaccinesDueSoonCount = await db.Vaccinations
                    .Where(v => v.NextDoseDate >= dateToday && v.NextDoseDate <= in30Days)
                    .Select(v => v.PetId)
                    .Distinct()
                    .CountAsync(),
                MonthReport = await reports.GetServiceReportAsync(monthStart, monthStart.AddMonths(1).AddDays(-1))
            };

            // Same service method as the Appointments page; null vet id = all vets.
            var pending = await appointments.GetStaffAppointmentsAsync(null, AppointmentStatus.Pending, null);
            model.Pending = pending.Where(a => a.StartTime > now).OrderBy(a => a.StartTime).Take(5).ToList();

            var todays = await appointments.GetStaffAppointmentsAsync(null, null, DateOnly.FromDateTime(today));
            model.Today = todays
                .Where(a => a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved or AppointmentStatus.Completed)
                .OrderBy(a => a.StartTime)
                .ToList();

            return View(model);
        }
    }
}
