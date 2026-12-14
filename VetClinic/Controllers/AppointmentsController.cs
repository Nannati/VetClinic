using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // A member's appointments: book, list, view and cancel.
    [Authorize(Roles = Roles.Member)]
    public class AppointmentsController(
        IAppointmentService appointments,
        IPetService pets,
        ICatalogService catalog,
        IClinicSettingsService clinic) : Controller
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            // For the "quick book" shortcuts shown when there is nothing upcoming.
            ViewData["Services"] = await catalog.GetServicesAsync(onlyActive: true);
            return View(await appointments.GetOwnerAppointmentsAsync(UserId));
        }

        public async Task<IActionResult> Details(int id)
        {
            var appointment = await appointments.GetOwnerAppointmentAsync(UserId, id);
            return appointment is null ? NotFound() : View(appointment);
        }

        // Steps 1 and 2 of booking. The search form uses GET, so the choices are in the URL:
        // /Appointments/Book?petId=1&serviceId=2&date=2026-12-14
        public async Task<IActionResult> Book(int? petId, int? serviceId, DateOnly? date)
        {
            var model = new BookingViewModel { PetId = petId, ServiceId = serviceId, Date = date };
            await FillPageAsync(model);

            // A member with only one pet skips the "which pet" step.
            if (model.PetId is null && model.Pets.Count == 1)
            {
                model.PetId = int.Parse(model.Pets[0].Value);
                await FillPageAsync(model);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(
            [Bind("PetId,ServiceId,Date,Slot,OwnerNote")] BookingViewModel model)
        {
            // Turn "2|09:30" back into a vet id and a time.
            var parts = model.Slot?.Split('|') ?? [];
            int vetId = 0;
            TimeOnly time = default;
            var slotOk = parts.Length == 2
                && int.TryParse(parts[0], out vetId)
                && TimeOnly.TryParseExact(parts[1], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

            if (ModelState.IsValid && (!slotOk || model.PetId is null || model.ServiceId is null || model.Date is null))
                ModelState.AddModelError(string.Empty, "Choose a pet, a service, a date and a time.");

            if (!ModelState.IsValid)
            {
                await FillPageAsync(model);
                return View(model);
            }

            var request = new BookingRequest(model.PetId!.Value, vetId, model.ServiceId!.Value,
                model.Date!.Value.ToDateTime(time), model.OwnerNote);
            var (result, appointmentId) = await appointments.BookAsync(UserId, request);

            if (!result.Succeeded)
            {
                // For example: someone else took this time a moment ago.
                ModelState.AddModelError(string.Empty, result.Error!);
                model.Slot = null;
                await FillPageAsync(model);
                return View(model);
            }

            TempData["Success"] = "Your appointment request was sent. It stays pending until the clinic approves it.";
            return RedirectToAction(nameof(Details), new { id = appointmentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (await appointments.GetOwnerAppointmentAsync(UserId, id) is null)
                return NotFound();

            var result = await appointments.CancelAsync(UserId, id);
            if (result.Succeeded)
                TempData["Success"] = "Appointment cancelled.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id });
        }

        // Lists for the drop-downs, and the free times once pet, service and date are chosen.
        private async Task FillPageAsync(BookingViewModel model)
        {
            var myPets = await pets.GetPetsAsync(UserId);
            model.Pets = myPets
                .Select(p => new SelectListItem($"{p.Name} ({p.Species})", p.Id.ToString()))
                .ToList();
            model.MyPets = myPets;
            model.Services = await catalog.GetServicesAsync(onlyActive: true);

            var clinicInfo = await clinic.GetAsync();
            model.ClosedDays = clinicInfo?.WorkingHours.Where(h => h.IsClosed).Select(h => h.DayOfWeek).ToHashSet() ?? [];
            model.SelectedService = model.Services.FirstOrDefault(s => s.Id == model.ServiceId);

            var petIsMine = myPets.Any(p => p.Id == model.PetId);
            if (petIsMine && model.SelectedService is not null && model.Date is DateOnly date)
                model.FreeTimes = await appointments.GetFreeTimesAsync(model.SelectedService.Id, date);
        }
    }
}
