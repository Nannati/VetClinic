using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers
{
    // CRUD pages for vet specialties (küçük hayvan, egzotik hayvan, cerrahi...).
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public class SpecialtiesController(ICatalogService catalog) : Controller
    {
        public async Task<IActionResult> Index()
        {
            return View(await catalog.GetSpecialtiesAsync());
        }

        public IActionResult Create()
        {
            return View(new Specialty());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Specialty specialty)
        {
            if (!ModelState.IsValid)
                return View(specialty);

            var result = await catalog.CreateSpecialtyAsync(specialty);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(Specialty.Name), result.Error!);
                return View(specialty);
            }

            TempData["Success"] = $"\"{specialty.Name}\" uzmanlık alanı eklendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var specialty = await catalog.GetSpecialtyAsync(id);
            return specialty is null ? NotFound() : View(specialty);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Specialty specialty)
        {
            if (id != specialty.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(specialty);

            var result = await catalog.UpdateSpecialtyAsync(specialty);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(Specialty.Name), result.Error!);
                return View(specialty);
            }

            TempData["Success"] = $"\"{specialty.Name}\" uzmanlık alanı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var specialty = await catalog.GetSpecialtyAsync(id);
            return specialty is null ? NotFound() : View(specialty);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await catalog.DeleteSpecialtyAsync(id);
            if (result.Succeeded)
                TempData["Success"] = "Uzmanlık alanı silindi.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
