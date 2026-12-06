using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public class AvailabilityService(AppDbContext db) : IAvailabilityService
{
    private const int SlotStepMinutes = 30;

    private static AvailabilityDto ToDto(VeterinarianAvailability a) =>
        new(a.Id, a.VeterinarianId, a.DayOfWeek, a.StartTime, a.EndTime);

    private static HashSet<int> WorkingDays(ClinicSettings s) =>
        s.WorkingDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(int.Parse).ToHashSet();

    public async Task<List<AvailabilityDto>> GetByVeterinarianAsync(int veterinarianId)
    {
        var list = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        // Pazartesi-Pazar sıralaması için bellekte sıralanır (Pazar = 0 sona alınır)
        return list.OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(ToDto).ToList();
    }

    public async Task<ServiceResult<AvailabilityDto>> AddAsync(int veterinarianId, AvailabilityInputDto input)
    {
        if (!await db.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
            return ServiceResult<AvailabilityDto>.NotFoundResult("Hekim bulunamadı.");

        if (input.EndTime <= input.StartTime)
            return ServiceResult<AvailabilityDto>.Fail("Bitiş saati başlangıçtan sonra olmalıdır.");

        var settings = await db.ClinicSettings.AsNoTracking().FirstAsync();
        if (!WorkingDays(settings).Contains((int)input.DayOfWeek))
            return ServiceResult<AvailabilityDto>.Fail("Klinik bu gün çalışmıyor.");

        if (input.StartTime < settings.OpenTime || input.EndTime > settings.CloseTime)
            return ServiceResult<AvailabilityDto>.Fail(
                $"Müsaitlik klinik çalışma saatleri içinde olmalıdır ({settings.OpenTime:HH\\:mm}-{settings.CloseTime:HH\\:mm}).");

        var sameDay = await db.VeterinarianAvailabilities
            .Where(a => a.VeterinarianId == veterinarianId && a.DayOfWeek == input.DayOfWeek)
            .ToListAsync();
        if (sameDay.Any(a => input.StartTime < a.EndTime && input.EndTime > a.StartTime))
            return ServiceResult<AvailabilityDto>.Fail("Bu aralık hekimin mevcut bir müsaitlik aralığıyla çakışıyor.");

        var entity = new VeterinarianAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = input.DayOfWeek,
            StartTime = input.StartTime,
            EndTime = input.EndTime
        };
        db.VeterinarianAvailabilities.Add(entity);
        await db.SaveChangesAsync();
        return ServiceResult<AvailabilityDto>.Ok(ToDto(entity));
    }

    public async Task<ServiceResult> DeleteAsync(int availabilityId)
    {
        var entity = await db.VeterinarianAvailabilities.FindAsync(availabilityId);
        if (entity == null) return ServiceResult.NotFoundResult("Müsaitlik kaydı bulunamadı.");

        db.VeterinarianAvailabilities.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service == null)
            return ServiceResult<List<AvailableSlotDto>>.NotFoundResult("Hizmet bulunamadı.");

        var slots = new List<AvailableSlotDto>();
        var settings = await db.ClinicSettings.AsNoTracking().FirstAsync();
        if (!WorkingDays(settings).Contains((int)date.DayOfWeek))
            return ServiceResult<List<AvailableSlotDto>>.Ok(slots);

        var vets = await db.Veterinarians.AsNoTracking()
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .Include(v => v.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek))
            .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var busy = await db.Appointments.AsNoTracking()
            .Where(a => a.StartTime >= dayStart && a.StartTime < dayEnd
                     && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        foreach (var vet in vets)
        {
            foreach (var av in vet.Availabilities)
            {
                var from = date.ToDateTime(av.StartTime > settings.OpenTime ? av.StartTime : settings.OpenTime);
                var to = date.ToDateTime(av.EndTime < settings.CloseTime ? av.EndTime : settings.CloseTime);

                for (var start = from; start.AddMinutes(service.DurationMinutes) <= to; start = start.AddMinutes(SlotStepMinutes))
                {
                    var end = start.AddMinutes(service.DurationMinutes);
                    if (start < now) continue;

                    // Aralıklar, biri diğerinin bitişinden önce başlıyorsa çakışır
                    var taken = busy.Any(b => b.VeterinarianId == vet.Id && start < b.EndTime && end > b.StartTime);
                    if (!taken) slots.Add(new AvailableSlotDto(vet.Id, vet.FullName, start, end));
                }
            }
        }

        return ServiceResult<List<AvailableSlotDto>>.Ok(
            slots.OrderBy(s => s.Start).ThenBy(s => s.VeterinarianName).ToList());
    }
}