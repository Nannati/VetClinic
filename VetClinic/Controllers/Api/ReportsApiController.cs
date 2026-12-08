using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api
{
    // Admin only: a member or vet token gets 403.
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = Roles.Admin, AuthenticationSchemes = ApiAuth.Schemes)]
    public class ReportsApiController(IReportService reports) : ControllerBase
    {
        // GET /api/reports/services?from=2026-12-01&to=2026-12-31  (default: this month)
        [HttpGet("services")]
        public async Task<ActionResult<ServiceReportDto>> GetServiceReport(DateOnly? from, DateOnly? to)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var start = from ?? new DateOnly(today.Year, today.Month, 1);
            var end = to ?? start.AddMonths(1).AddDays(-1);

            if (start > end)
                return Problem(title: "'from' must be before or equal to 'to'.", statusCode: 400);
            if (end.DayNumber - start.DayNumber > 366)
                return Problem(title: "The date range can be at most one year.", statusCode: 400);

            return await reports.GetServiceReportAsync(start, end);
        }
    }
}
