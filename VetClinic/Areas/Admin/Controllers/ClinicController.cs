using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Areas.Admin.Models;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers
{
    // The clinic's contact details and weekly opening hours.
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public class ClinicController(IClinicSettingsService settings) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var clinic = await settings.GetAsync();
            if (clinic is null)
                return NotFound();

            return View(new ClinicFormViewModel
            {
                Name = clinic.Name,
                Address = clinic.Address,
                Phone = clinic.Phone,
                Days = WeekDays.Week.Select(day =>
                {
                    var hours = clinic.WorkingHours.FirstOrDefault(h => h.DayOfWeek == day);
                    return new ClinicDayViewModel
                    {
                        Day = day,
                        Open = hours?.OpenTime ?? default(TimeOnly),
                        Close = hours?.CloseTime ?? default(TimeOnly),
                        IsClosed = hours?.IsClosed ?? true
                    };
                }).ToList()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ClinicFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var days = model.Days
                .Select(d => new ClinicDayInput(d.Day, d.Open!.Value, d.Close!.Value, d.IsClosed))
                .ToList();

            var result = await settings.UpdateAsync(model.Name, model.Address, model.Phone, days);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return View(model);
            }

            TempData["Success"] = "Clinic details saved.";
            return RedirectToAction(nameof(Index));
        }
    }
}
