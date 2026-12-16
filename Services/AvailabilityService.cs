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

    public async Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? ignoreAppointmentId = null)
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
             && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
             && (ignoreAppointmentId == null || a.Id != ignoreAppointmentId))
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
    public async Task<ServiceResult<List<AvailableVeterinarianDto>>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date)
    {
        var slots = await GetAvailableSlotsAsync(serviceId, date);
        if (!slots.Success)
            return slots.NotFound
                ? ServiceResult<List<AvailableVeterinarianDto>>.NotFoundResult(slots.Message!)
                : ServiceResult<List<AvailableVeterinarianDto>>.Fail(slots.Message!);

        var vets = slots.Data!
            .GroupBy(s => new { s.VeterinarianId, s.VeterinarianName })
            .Select(g => new AvailableVeterinarianDto(
                g.Key.VeterinarianId,
                g.Key.VeterinarianName,
                g.Select(s => s.Start).OrderBy(s => s).ToList()))
            .OrderBy(v => v.VeterinarianName)
            .ToList();

        return ServiceResult<List<AvailableVeterinarianDto>>.Ok(vets);
    }
    public async Task<ServiceResult> ValidateSlotAsync(int veterinarianId, int serviceId, DateTime start, int? ignoreAppointmentId = null)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service == null) return ServiceResult.NotFoundResult("Hizmet bulunamadı.");

        var vet = await db.Veterinarians.AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.IsActive);
        if (vet == null) return ServiceResult.NotFoundResult("Hekim bulunamadı.");

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            return ServiceResult.Fail($"{vet.FullName} bu hizmeti vermiyor.");

        if (start <= DateTime.Now)
            return ServiceResult.Fail("Geçmiş bir zamana randevu alınamaz.");

        var end = start.AddMinutes(service.DurationMinutes);
        var settings = await db.ClinicSettings.AsNoTracking().FirstAsync();

        if (!WorkingDays(settings).Contains((int)start.DayOfWeek))
            return ServiceResult.Fail("Klinik seçilen gün kapalı.");

        // Hizmet süresi dahil bitiş saati de klinik saatleri içinde kalmalı (gece yarısını aşan randevu olmaz)
        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);
        if (end.Date != start.Date || startTime < settings.OpenTime || endTime > settings.CloseTime)
            return ServiceResult.Fail(
                $"Randevu klinik çalışma saatleri içinde bitmelidir ({settings.OpenTime:HH\\:mm}-{settings.CloseTime:HH\\:mm}). " +
                $"Bu hizmet {service.DurationMinutes} dakika sürüyor.");

        // Hizmetin tamamı hekimin tek bir müsaitlik aralığına sığmalı
        var fits = vet.Availabilities.Any(a =>
            a.DayOfWeek == start.DayOfWeek && startTime >= a.StartTime && endTime <= a.EndTime);
        if (!fits)
            return ServiceResult.Fail($"{vet.FullName} seçilen saat aralığında müsait değil.");

        // Bekliyor ve Onaylandı randevular saati bloklar; Reddedilen/İptal bloklamaz
        var conflict = await db.Appointments.AsNoTracking()
    .Where(a => a.VeterinarianId == veterinarianId
             && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
             && (ignoreAppointmentId == null || a.Id != ignoreAppointmentId)
             && start < a.EndTime && end > a.StartTime)
    .Select(a => new { a.StartTime, a.EndTime })
    .FirstOrDefaultAsync();
        if (conflict != null)
            return ServiceResult.Fail(
                $"{vet.FullName} için {conflict.StartTime:HH:mm}-{conflict.EndTime:HH:mm} arasında başka bir randevu var.");

        return ServiceResult.Ok();
    }
}