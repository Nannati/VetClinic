using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Controllers
{
    // "My Schedule": a vet's own appointments. The vet approves or rejects requests,
    // then completes the appointment by writing the examination note.
    [Authorize(Roles = Roles.Veterinarian)]
    public class ScheduleController(IAppointmentService appointments, IVeterinarianService vets) : Controller
    {
        // The vet profile of the logged-in account. Every query below is limited to it,
        // so another vet's appointment always gives 404.
        private Task<int?> MyVetIdAsync() =>
            vets.GetIdByUserIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // "Today": the vet's start page.
        public async Task<IActionResult> Today()
        {
            var vetId = await MyVetIdAsync();
            if (vetId is null)
                return Forbid();

            var all = await appointments.GetStaffAppointmentsAsync(vetId, null, null);
            var now = DateTime.Now;
            var today = DateTime.Today;
            var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)); // Monday
            var user = await vets.GetAsync(vetId.Value);

            // LINQ on the vet's appointments. Rejected and cancelled ones are left out.
            var active = all.Where(a => a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved or AppointmentStatus.Completed).ToList();

            return View(new VetTodayViewModel
            {
                FirstName = user?.User?.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "",
                Today = active.Where(a => a.StartTime.Date == today).OrderBy(a => a.StartTime).ToList(),
                WaitingForApproval = active.Where(a => a.Status == AppointmentStatus.Pending && a.StartTime > now)
                                           .OrderBy(a => a.StartTime).Take(5).ToList(),
                ThisWeekCount = active.Count(a => a.StartTime >= weekStart && a.StartTime < weekStart.AddDays(7))
            });
        }

        public async Task<IActionResult> Index(AppointmentStatus? status, DateOnly? date)
        {
            var vetId = await MyVetIdAsync();
            if (vetId is null)
                return Forbid(); // a vet login without a vet profile

            return View(new StaffAppointmentListViewModel
            {
                Status = status,
                Date = date,
                Appointments = await appointments.GetStaffAppointmentsAsync(vetId, status, date)
            });
        }

        public async Task<IActionResult> Details(int id)
        {
            var appointment = await FindAsync(id);
            return appointment is null ? NotFound() : View(appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? returnUrl)
        {
            if (await FindAsync(id) is null)
                return NotFound();

            SetMessage(await appointments.ApproveAsync(await MyVetIdAsync(), id), "Appointment approved.");

            // The Today page sends its own address, so the vet stays there.
            if (Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            if (await FindAsync(id) is null)
                return NotFound();

            SetMessage(await appointments.RejectAsync(await MyVetIdAsync(), id, reason), "Appointment rejected.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // The form for completing the appointment with an examination note.
        public async Task<IActionResult> Complete(int id)
        {
            var appointment = await FindAsync(id);
            if (appointment is null)
                return NotFound();

            if (!AppointmentService.CanComplete(appointment))
            {
                TempData["Error"] = "Only approved appointments that have already started can be completed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return NoteForm(appointment, new ExaminationNote(), nameof(Complete));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id, [Bind("Diagnosis,Treatment,Notes")] ExaminationNote note)
        {
            var appointment = await FindAsync(id);
            if (appointment is null)
                return NotFound();

            if (!ModelState.IsValid)
                return NoteForm(appointment, note, nameof(Complete));

            var result = await appointments.CompleteAsync(appointment.VeterinarianId, id, note);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return NoteForm(appointment, note, nameof(Complete));
            }

            TempData["Success"] = "Appointment completed and the examination note was saved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> EditNote(int id)
        {
            var appointment = await FindAsync(id);
            if (appointment?.ExaminationNote is null)
                return NotFound();

            return NoteForm(appointment, appointment.ExaminationNote, nameof(EditNote));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditNote(int id, [Bind("Diagnosis,Treatment,Notes")] ExaminationNote note)
        {
            var appointment = await FindAsync(id);
            if (appointment?.ExaminationNote is null)
                return NotFound();

            if (!ModelState.IsValid)
                return NoteForm(appointment, note, nameof(EditNote));

            var result = await appointments.UpdateNoteAsync(appointment.VeterinarianId, id, note);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return NoteForm(appointment, note, nameof(EditNote));
            }

            TempData["Success"] = "Examination note updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- Helpers ----------

        private async Task<Appointment?> FindAsync(int id)
        {
            var vetId = await MyVetIdAsync();
            return vetId is null ? null : await appointments.GetStaffAppointmentAsync(vetId, id);
        }

        // One page (Note.cshtml) is used for both "Complete" and "Edit note".
        private ViewResult NoteForm(Appointment appointment, ExaminationNote note, string action)
        {
            ViewData["Appointment"] = appointment;
            ViewData["FormAction"] = action;
            return View("Note", note);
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
