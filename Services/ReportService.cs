using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public class ReportService(AppDbContext db) : IReportService
{
    public async Task<ServiceResult<ServiceReportDto>> GetServiceReportAsync(DateOnly? from, DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<ServiceReportDto>.Fail("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        // Ciroya yalnızca onaylanmış ve tamamlanmış randevular girer
        var query = db.Appointments.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed);

        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }
        if (to.HasValue)
        {
            // Bitiş günü dahil olsun diye ertesi günün başlangıcına kadar alınır
            var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < endExclusive);
        }

        var grouped = await query
            .GroupBy(a => new { a.ServiceId, a.Service!.Name })
            .Select(g => new ServiceReportRowDto(g.Key.ServiceId, g.Key.Name, g.Count(), g.Sum(a => a.Price)))
            .ToListAsync();

        // SQLite decimal sıralayamadığı için sıralama bellekte yapılır
        var rows = grouped.OrderByDescending(r => r.Revenue).ThenBy(r => r.ServiceName).ToList();

        return ServiceResult<ServiceReportDto>.Ok(new ServiceReportDto(
            from, to, rows.Sum(r => r.AppointmentCount), rows.Sum(r => r.Revenue), rows));
    }
}