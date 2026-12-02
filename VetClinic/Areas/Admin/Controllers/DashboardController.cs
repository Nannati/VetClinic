using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Areas.Admin.Models;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]   // only the Admin role can open any page here
    public class DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var model = new DashboardViewModel
            {
                ServiceCount = await db.ClinicServices.CountAsync(),
                SpecialtyCount = await db.Specialties.CountAsync(),
                VeterinarianCount = await db.Veterinarians.CountAsync(),
                MemberCount = (await userManager.GetUsersInRoleAsync(Roles.Member)).Count,
                PetCount = await db.Pets.CountAsync(),
                PendingAppointmentCount = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                TodayAppointmentCount = await db.Appointments.CountAsync(a => a.StartTime >= today && a.StartTime < tomorrow)
            };

            return View(model);
        }
    }
}
