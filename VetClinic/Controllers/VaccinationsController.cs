using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // Add, edit and delete vaccination records. They are listed on the pet's details page.
    [Authorize(Roles = Roles.Member)]
    public class VaccinationsController(IVaccinationService vaccinations, IPetService pets) : Controller
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // /Vaccinations/Create?petId=5
        public async Task<IActionResult> Create(int petId)
        {
            var pet = await pets.GetPetAsync(UserId, petId);
            if (pet is null)
                return NotFound();

            return View(new VaccinationFormViewModel { PetId = pet.Id, PetName = pet.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("PetId,VaccineName,DateGiven,NextDoseDate,Notes")] VaccinationFormViewModel form)
        {
            var pet = await pets.GetPetAsync(UserId, form.PetId);
            if (pet is null)
                return NotFound();

            form.PetName = pet.Name;
            if (!ModelState.IsValid)
                return View(form);

            var result = await vaccinations.CreateAsync(UserId, form.ToVaccination());
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return View(form);
            }

            TempData["Success"] = $"\"{form.VaccineName}\" was added to {pet.Name}'s records.";
            return RedirectToAction("Details", "Pets", new { id = pet.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var vaccination = await vaccinations.GetAsync(UserId, id);
            return vaccination is null ? NotFound() : View(VaccinationFormViewModel.FromVaccination(vaccination));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id,
            [Bind("Id,VaccineName,DateGiven,NextDoseDate,Notes")] VaccinationFormViewModel form)
        {
            if (id != form.Id)
                return BadRequest();

            // The pet is taken from the saved record, not from the form.
            var existing = await vaccinations.GetAsync(UserId, id);
            if (existing is null)
                return NotFound();

            form.PetId = existing.PetId;
            form.PetName = existing.Pet!.Name;
            if (!ModelState.IsValid)
                return View(form);

            var result = await vaccinations.UpdateAsync(UserId, form.ToVaccination());
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return View(form);
            }

            TempData["Success"] = $"\"{form.VaccineName}\" was updated.";
            return RedirectToAction("Details", "Pets", new { id = form.PetId });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var vaccination = await vaccinations.GetAsync(UserId, id);
            return vaccination is null ? NotFound() : View(vaccination);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vaccination = await vaccinations.GetAsync(UserId, id);
            if (vaccination is null)
                return NotFound();

            await vaccinations.DeleteAsync(UserId, id);
            TempData["Success"] = "Vaccination record deleted.";
            return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
        }
    }
}
