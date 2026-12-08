using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    // The logged-in member's own pets. Another user's pet gives 404.
    [ApiController]
    [Route("api/pets")]
    [Authorize(Roles = Roles.Member, AuthenticationSchemes = ApiAuth.Schemes)]
    public class PetsApiController(IPetService pets) : ControllerBase
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // GET /api/pets
        [HttpGet]
        public async Task<ActionResult<List<PetDto>>> GetPets()
        {
            var list = await pets.GetPetsAsync(UserId);
            return list.Select(p => p.ToDto()).ToList();
        }

        // GET /api/pets/1
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PetDto>> GetPet(int id)
        {
            var pet = await pets.GetPetAsync(UserId, id);
            return pet is null ? NotFound() : pet.ToDto();
        }

        // GET /api/pets/1/vaccinations
        [HttpGet("{id:int}/vaccinations")]
        public async Task<ActionResult<PetVaccinationsDto>> GetVaccinations(int id)
        {
            var pet = await pets.GetPetWithVaccinationsAsync(UserId, id);
            return pet is null ? NotFound() : pet.ToVaccinationsDto();
        }
    }
}
