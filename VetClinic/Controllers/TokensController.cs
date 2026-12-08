using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // "Access Tokens": personal keys for the REST API and the MCP server (AI assistants).
    // Any logged-in user can make them; a token has the same rights as its owner.
    [Authorize]
    public class TokensController(IApiTokenService tokens) : Controller
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            return View(await tokens.GetTokensAsync(UserId));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Required(ErrorMessage = "Name is required."), StringLength(50)] string? name)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Enter a name of at most 50 characters.";
                return RedirectToAction(nameof(Index));
            }

            var (result, token) = await tokens.CreateAsync(UserId, name!.Trim());
            if (!result.Succeeded)
                TempData["Error"] = result.Error;
            else
                TempData["NewToken"] = token; // shown once; only its hash is stored

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await tokens.DeleteAsync(UserId, id);
            if (result.Succeeded)
                TempData["Success"] = "Token deleted. Apps using it can no longer log in.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
