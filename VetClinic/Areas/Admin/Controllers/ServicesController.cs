using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers
{
    // CRUD pages for clinic services (examination, vaccination, surgery...).
    // The controller only handles HTTP; the rules live in CatalogService.
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public class ServicesController(ICatalogService catalog) : Controller
    {
        public async Task<IActionResult> Index()
        {
            return View(await catalog.GetServicesAsync());
        }

        public IActionResult Create()
        {
            return View(new ClinicService { DurationMinutes = 30 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,DurationMinutes,Price,IsActive")] ClinicService service)
        {
            // Server-side validation (the same attributes also drive client-side validation).
            if (!ModelState.IsValid)
                return View(service);

            var result = await catalog.CreateServiceAsync(service);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(ClinicService.Name), result.Error!);
                return View(service);
            }

            TempData["Success"] = $"\"{service.Name}\" was added.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var service = await catalog.GetServiceAsync(id);
            return service is null ? NotFound() : View(service);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id,
            [Bind("Id,Name,Description,DurationMinutes,Price,IsActive")] ClinicService service)
        {
            if (id != service.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(service);

            var result = await catalog.UpdateServiceAsync(service);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(ClinicService.Name), result.Error!);
                return View(service);
            }

            TempData["Success"] = $"\"{service.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var service = await catalog.GetServiceAsync(id);
            return service is null ? NotFound() : View(service);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await catalog.DeleteServiceAsync(id);
            if (result.Succeeded)
                TempData["Success"] = "Service deleted.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
