using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public class ClinicSettingsService(AppDbContext db) : IClinicSettingsService
{
    public async Task<ClinicSettingsDto> GetAsync()
    {
        var s = await db.ClinicSettings.AsNoTracking().FirstAsync();
        return new ClinicSettingsDto
        {
            Name = s.Name,
            OpenTime = s.OpenTime,
            CloseTime = s.CloseTime,
            WorkingDays = s.WorkingDays
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(int.Parse).ToList()
        };
    }

    public async Task<ServiceResult> UpdateAsync(ClinicSettingsDto input)
    {
        if (input.CloseTime <= input.OpenTime)
            return ServiceResult.Fail("Kapanış saati açılış saatinden sonra olmalıdır.");

        var days = input.WorkingDays.Distinct().ToList();
        if (days.Count == 0)
            return ServiceResult.Fail("En az bir çalışma günü seçilmelidir.");
        if (days.Any(d => d < 0 || d > 6))
            return ServiceResult.Fail("Geçersiz gün seçimi.");

        var entity = await db.ClinicSettings.FirstAsync();
        entity.Name = input.Name.Trim();
        entity.OpenTime = input.OpenTime;
        entity.CloseTime = input.CloseTime;
        // Pazartesi'den başlayarak sıralı saklanır (Pazar = 0 sona alınır)
        entity.WorkingDays = string.Join(",", days.OrderBy(d => d == 0 ? 7 : d));

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}