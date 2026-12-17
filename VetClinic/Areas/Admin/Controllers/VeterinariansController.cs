using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Areas.Admin.Models;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers
{
    // Vet management: account, specialties, services and weekly hours.
    // [FromRoute] makes sure the id always comes from the address, not from a form field.
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public class VeterinariansController(IVeterinarianService vets, ICatalogService catalog, SitePhotos sitePhotos) : Controller
    {
        public async Task<IActionResult> Index()
        {
            return View(await vets.GetAllAsync());
        }

        public async Task<IActionResult> Details([FromRoute] int id)
        {
            var vet = await vets.GetAsync(id);
            return vet is null ? NotFound() : View(new VetDetailsViewModel { Vet = vet });
        }

        public async Task<IActionResult> Create()
        {
            await LoadOptionsAsync();
            return View(new VetCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VetCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var (result, vetId) = await vets.CreateAsync(model.Email, model.Password, ToInput(model));
                if (result.Succeeded)
                {
                    TempData["Success"] = $"\"{model.FullName}\" was added. Now enter their working hours.";
                    return RedirectToAction(nameof(Details), new { id = vetId });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await LoadOptionsAsync();
            return View(model);
        }

        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var vet = await vets.GetAsync(id);
            if (vet is null)
                return NotFound();

            await LoadOptionsAsync();
            return View(new VetEditViewModel
            {
                FullName = vet.User!.FullName,
                Title = vet.Title,
                Bio = vet.Bio,
                SpecialtyIds = vet.Specialties.Select(s => s.Id).ToList(),
                ServiceIds = vet.Services.Select(s => s.Id).ToList(),
                CurrentPhotoUrl = sitePhotos.Vet(vet)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, VetEditViewModel model)
        {
            var existing = await vets.GetAsync(id);
            if (existing is null)
                return NotFound();

            // Not a form field: shown again if the page comes back with errors.
            model.CurrentPhotoUrl = sitePhotos.Vet(existing);

            if (ModelState.IsValid)
            {
                var result = await vets.UpdateAsync(id, ToInput(model));
                if (result.Succeeded)
                {
                    TempData["Success"] = $"\"{model.FullName}\" was updated.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await LoadOptionsAsync();
            return View(model);
        }

        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var vet = await vets.GetAsync(id);
            return vet is null ? NotFound() : View(vet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            SetMessage(await vets.DeleteAsync(id), "Veterinarian deleted.");
            return RedirectToAction(nameof(Index));
        }

        // ---------- Weekly hours (on the Details page) ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddHours([FromRoute] int id, [Bind(Prefix = "NewHours")] AvailabilityFormViewModel hours)
        {
            if (ModelState.IsValid)
            {
                var result = await vets.AddAvailabilityAsync(
                    id, hours.DayOfWeek!.Value, hours.StartTime!.Value, hours.EndTime!.Value);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Working hours added.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }

            // Show the page again with the errors and what the admin typed.
            var vet = await vets.GetAsync(id);
            return vet is null
                ? NotFound()
                : View(nameof(Details), new VetDetailsViewModel { Vet = vet, NewHours = hours });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteHours([FromRoute] int id, int availabilityId)
        {
            SetMessage(await vets.DeleteAvailabilityAsync(id, availabilityId), "Working hours deleted.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- Helpers ----------

        private static VeterinarianInput ToInput(VetEditViewModel m) =>
            new(m.FullName, m.Title, m.Bio, m.SpecialtyIds, m.ServiceIds, m.Photo, m.RemovePhoto, m.NewSpecialties);

        // Options for the checkboxes in the form.
        private async Task LoadOptionsAsync()
        {
            ViewBag.Specialties = await catalog.GetSpecialtiesAsync();
            ViewBag.Services = await catalog.GetServicesAsync();
        }

        private void SetMessage(ServiceResult result, string success)
        {
            if (result.Succeeded)
                TempData["Success"] = success;
            else
                TempData["Error"] = result.Error;
        }
    }
}
