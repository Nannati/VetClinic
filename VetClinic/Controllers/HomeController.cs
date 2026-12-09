using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    public class HomeController(
        IClinicSettingsService clinicSettings,
        ICatalogService catalog,
        IVeterinarianService veterinarians) : Controller
    {
        // Public home page: what the clinic offers, who works there and when it is open.
        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                Clinic = await clinicSettings.GetAsync(),
                Services = await catalog.GetServicesAsync(onlyActive: true),
                Veterinarians = await veterinarians.GetAllAsync()
            };
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
