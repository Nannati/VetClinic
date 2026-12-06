using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // "My Pets": a member's own pets. Another user's pet always gives 404.
    [Authorize(Roles = Roles.Member)]
    public class PetsController(IPetService pets, IPhotoStorage photos) : Controller
    {
        // Id of the logged-in user, read from the login cookie (not from the URL or form).
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            return View(await pets.GetPetsAsync(UserId));
        }

        public async Task<IActionResult> Details(int id)
        {
            var pet = await pets.GetPetWithVaccinationsAsync(UserId, id);
            return pet is null ? NotFound() : View(pet);
        }

        // Sends the photo file, only to the pet's owner.
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Photo(int id)
        {
            var pet = await pets.GetPetAsync(UserId, id);
            if (pet?.PhotoPath is null)
                return NotFound();

            var path = photos.GetFilePath(pet.PhotoPath);
            if (path is null)
                return NotFound();

            return PhysicalFile(path, path.EndsWith(".png") ? "image/png" : "image/jpeg");
        }

        public IActionResult Create()
        {
            return View(new PetFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Species,Breed,BirthDate,WeightKg,Photo")] PetFormViewModel form)
        {
            if (!ModelState.IsValid)
                return View(form);

            var result = await pets.CreatePetAsync(UserId, form.ToPet(), form.Photo);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(form.Photo), result.Error!);
                return View(form);
            }

            TempData["Success"] = $"\"{form.Name}\" was added.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var pet = await pets.GetPetAsync(UserId, id);
            return pet is null ? NotFound() : View(PetFormViewModel.FromPet(pet));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id,
            [Bind("Id,Name,Species,Breed,BirthDate,WeightKg,Photo,RemovePhoto")] PetFormViewModel form)
        {
            if (id != form.Id)
                return BadRequest();

            var pet = await pets.GetPetAsync(UserId, id);
            if (pet is null)
                return NotFound();

            form.HasPhoto = pet.PhotoPath is not null;
            if (!ModelState.IsValid)
                return View(form);

            var result = await pets.UpdatePetAsync(UserId, form.ToPet(), form.Photo, form.RemovePhoto);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(form.Photo), result.Error!);
                return View(form);
            }

            TempData["Success"] = $"\"{form.Name}\" was updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var pet = await pets.GetPetAsync(UserId, id);
            return pet is null ? NotFound() : View(pet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await pets.GetPetAsync(UserId, id) is null)
                return NotFound();

            var result = await pets.DeletePetAsync(UserId, id);
            if (result.Succeeded)
                TempData["Success"] = "Pet deleted.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
