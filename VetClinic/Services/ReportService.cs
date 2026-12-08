using Microsoft.EntityFrameworkCore;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public interface IReportService
    {
        // How many appointments each service had between two dates, and the income from completed ones.
        Task<ServiceReportDto> GetServiceReportAsync(DateOnly from, DateOnly to);
    }

    public class ReportService(ApplicationDbContext db) : IReportService
    {
        public async Task<ServiceReportDto> GetServiceReportAsync(DateOnly from, DateOnly to)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue); // "to" is included

            // LINQ GroupBy: one row per service. EF Core turns this into a SQL GROUP BY,
            // so the counting and adding up is done by the database.
            var rows = await db.Appointments
                .Where(a => a.StartTime >= start && a.StartTime < end
                            && (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed))
                .GroupBy(a => new { a.ClinicServiceId, a.ClinicService!.Name })
                .Select(g => new ServiceReportRowDto(
                    g.Key.ClinicServiceId,
                    g.Key.Name,
                    g.Count(),
                    g.Count(a => a.Status == AppointmentStatus.Completed),
                    g.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Price)))
                .ToListAsync();

            var ordered = rows.OrderByDescending(r => r.AppointmentCount).ThenBy(r => r.ServiceName).ToArray();
            return new ServiceReportDto(from, to, ordered.Sum(r => r.AppointmentCount), ordered.Sum(r => r.Revenue), ordered);
        }
    }
}
