using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Areas.Admin.Models;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers
{
    // All appointments of the clinic. The admin can approve, reject and delete;
    // completing and writing the examination note is left to the vet.
    [Area("Admin")]
    [Authorize(Roles = Roles.Admin)]
    public class AppointmentsController(IAppointmentService appointments, IVeterinarianService vets) : Controller
    {
        // In the service calls, vetId = null means "every vet". Here the admin can also
        // pick one vet in the filter, which uses the same parameter.
        public async Task<IActionResult> Index(AppointmentStatus? status, DateOnly? date, int? vetId)
        {
            var list = await appointments.GetStaffAppointmentsAsync(vetId, status, date);

            var allVets = await vets.GetAllAsync();
            return View(new StaffAppointmentListViewModel
            {
                Status = status,
                Date = date,
                VetId = vetId,
                Appointments = list,
                Vets = allVets
                    .Select(v => new SelectListItem(AppointmentService.FullVetName(v), v.Id.ToString(), v.Id == vetId))
                    .ToList()
            });
        }

        public async Task<IActionResult> Details(int id)
        {
            var appointment = await appointments.GetStaffAppointmentAsync(null, id);
            return appointment is null ? NotFound() : View(appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? returnUrl)
        {
            SetMessage(await appointments.ApproveAsync(null, id), "Appointment approved.");

            // The overview page sends its own address, so the admin stays there.
            if (Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            SetMessage(await appointments.RejectAsync(null, id, reason), "Appointment rejected.");
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Edit([FromRoute] int id)
        {
            var appointment = await appointments.GetStaffAppointmentAsync(null, id);
            if (appointment is null)
                return NotFound();

            if (!AppointmentService.CanEdit(appointment))
            {
                TempData["Error"] = "Only upcoming pending or approved appointments can be changed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new AppointmentEditViewModel
            {
                VeterinarianId = appointment.VeterinarianId,
                Date = DateOnly.FromDateTime(appointment.StartTime),
                Time = TimeOnly.FromDateTime(appointment.StartTime),
                OwnerNote = appointment.OwnerNote
            };
            await FillEditPageAsync(model, appointment);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id,
            [Bind("VeterinarianId,Date,Time,OwnerNote")] AppointmentEditViewModel model)
        {
            var appointment = await appointments.GetStaffAppointmentAsync(null, id);
            if (appointment is null)
                return NotFound();

            if (ModelState.IsValid)
            {
                var start = model.Date!.Value.ToDateTime(model.Time!.Value);
                var result = await appointments.UpdateAsync(id,
                    new AppointmentChange(model.VeterinarianId!.Value, start, model.OwnerNote));
                if (result.Succeeded)
                {
                    TempData["Success"] = "Appointment updated.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await FillEditPageAsync(model, appointment);
            return View(model);
        }

        // Only vets who offer this appointment's service can be chosen.
        private async Task FillEditPageAsync(AppointmentEditViewModel model, Appointment appointment)
        {
            model.Appointment = appointment;
            model.Vets = (await vets.GetAllAsync())
                .Where(v => v.Services.Any(s => s.Id == appointment.ClinicServiceId))
                .Select(v => new SelectListItem(AppointmentService.FullVetName(v), v.Id.ToString()))
                .ToList();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await appointments.DeleteAsync(id);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["Success"] = "Appointment deleted.";
            return RedirectToAction(nameof(Index));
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
