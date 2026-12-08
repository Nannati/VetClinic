using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    // The logged-in member's own appointments.
    [ApiController]
    [Route("api/appointments")]
    [Authorize(Roles = Roles.Member, AuthenticationSchemes = ApiAuth.Schemes)]
    public class AppointmentsApiController(IAppointmentService appointments) : ControllerBase
    {
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // GET /api/appointments?status=Pending&upcoming=true
        [HttpGet]
        public async Task<ActionResult<List<AppointmentDto>>> GetAppointments(AppointmentStatus? status, bool? upcoming)
        {
            var list = await appointments.GetOwnerAppointmentsAsync(UserId);

            // LINQ filters on the member's list; each one is used only when given.
            IEnumerable<Appointment> query = list;
            if (status is not null)
                query = query.Where(a => a.Status == status);
            if (upcoming == true)
                query = query.Where(a => a.StartTime >= DateTime.Now).OrderBy(a => a.StartTime);

            return query.Select(a => a.ToDto()).ToList();
        }

        // GET /api/appointments/7
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AppointmentDto>> GetAppointment(int id)
        {
            var appointment = await appointments.GetOwnerAppointmentAsync(UserId, id);
            return appointment is null ? NotFound() : appointment.ToDto();
        }

        // POST /api/appointments
        // 201 + the new appointment, 400 when a booking rule fails, 404 when the pet/vet/service doesn't exist.
        [HttpPost]
        public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentDto dto)
        {
            var request = new BookingRequest(dto.PetId, dto.VeterinarianId, dto.ServiceId, dto.StartTime!.Value, dto.Note);
            var (result, newId) = await appointments.BookAsync(UserId, request);
            if (!result.Succeeded)
                return result.IsNotFound
                    ? NotFound(new ProblemDetails { Title = result.Error, Status = 404 })
                    : Problem(title: result.Error, statusCode: 400);

            var created = await appointments.GetOwnerAppointmentAsync(UserId, newId);
            return CreatedAtAction(nameof(GetAppointment), new { id = newId }, created!.ToDto());
        }

        // POST /api/appointments/7/cancel
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await appointments.CancelAsync(UserId, id);
            if (!result.Succeeded)
                return result.IsNotFound
                    ? NotFound(new ProblemDetails { Title = result.Error, Status = 404 })
                    : Problem(title: result.Error, statusCode: 400);
            return NoContent();
        }
    }
}
