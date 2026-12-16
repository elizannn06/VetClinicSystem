using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public class AppointmentService(AppDbContext db, IAvailabilityService availability) : IAppointmentService
{
    private static readonly Expression<Func<Appointment, AppointmentDto>> ToDto = a => new AppointmentDto(
        a.Id, a.PetId, a.Pet!.Name,
        a.ServiceId, a.Service!.Name,
        a.VeterinarianId, a.Veterinarian!.FullName,
        a.StartTime, a.EndTime, a.DurationMinutes, a.Price,
        a.Status, a.ExaminationNote);

    public async Task<List<AppointmentDto>> GetMyAppointmentsAsync(string ownerId) =>
        await db.Appointments.AsNoTracking()
            .Where(a => a.Pet!.OwnerId == ownerId)
            .OrderByDescending(a => a.StartTime)
            .Select(ToDto)
            .ToListAsync();

    // Başkasının randevusu için de "yok" döner
    public async Task<AppointmentDto?> GetByIdAsync(int id, string ownerId) =>
        await db.Appointments.AsNoTracking()
            .Where(a => a.Id == id && a.Pet!.OwnerId == ownerId)
            .Select(ToDto)
            .FirstOrDefaultAsync();

    // Muayene geçmişi: hayvanın sahibi giriş yapan üye değilse "bulunamadı" döner
    public async Task<ServiceResult<List<AppointmentDto>>> GetCompletedByPetAsync(int petId, string ownerId)
    {
        if (!await db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == ownerId))
            return ServiceResult<List<AppointmentDto>>.NotFoundResult("Evcil hayvan bulunamadı.");

        var list = await db.Appointments.AsNoTracking()
            .Where(a => a.PetId == petId && a.Status == AppointmentStatus.Completed)
            .OrderByDescending(a => a.StartTime)
            .Select(ToDto)
            .ToListAsync();

        return ServiceResult<List<AppointmentDto>>.Ok(list);
    }

    public async Task<ServiceResult<AppointmentDto>> CreateAsync(string ownerId, AppointmentInputDto input)
    {
        if (input.StartTime is null)
            return ServiceResult<AppointmentDto>.Fail("Randevu saati seçiniz.");

        // Hayvan giriş yapan üyeye ait olmalı (IDOR koruması)
        if (!await db.Pets.AnyAsync(p => p.Id == input.PetId && p.OwnerId == ownerId))
            return ServiceResult<AppointmentDto>.NotFoundResult("Evcil hayvan bulunamadı.");

        // Saniye ve altı atılır
        var start = input.StartTime.Value;
        start = start.AddTicks(-(start.Ticks % TimeSpan.TicksPerMinute));

        var slot = await availability.ValidateSlotAsync(input.VeterinarianId, input.ServiceId, start);
        if (!slot.Success)
            return slot.NotFound
                ? ServiceResult<AppointmentDto>.NotFoundResult(slot.Message!)
                : ServiceResult<AppointmentDto>.Fail(slot.Message!);

        var service = await db.Services.AsNoTracking().FirstAsync(s => s.Id == input.ServiceId);
        var end = start.AddMinutes(service.DurationMinutes);

        // Aynı hayvan aynı saatte iki yerde olamaz
        var petBusy = await db.Appointments.AnyAsync(a => a.PetId == input.PetId
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
            && start < a.EndTime && end > a.StartTime);
        if (petBusy)
            return ServiceResult<AppointmentDto>.Fail("Bu evcil hayvanın aynı saatlerde başka bir randevusu var.");

        var entity = new Appointment
        {
            PetId = input.PetId,
            ServiceId = service.Id,
            VeterinarianId = input.VeterinarianId,
            StartTime = start,
            EndTime = end,
            Status = AppointmentStatus.Pending,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price
        };
        db.Appointments.Add(entity);
        await db.SaveChangesAsync();

        return ServiceResult<AppointmentDto>.Ok((await GetByIdAsync(entity.Id, ownerId))!);
    }

    public async Task<ServiceResult> UpdateAsync(int id, string ownerId, AppointmentInputDto input)
    {
        if (input.StartTime is null)
            return ServiceResult.Fail("Randevu saati seçiniz.");

        var entity = await db.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Randevu bulunamadı.");

        if (entity.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Fail("Yalnızca bekleyen veya onaylanmış randevular düzenlenebilir.");
        if (entity.StartTime <= DateTime.Now)
            return ServiceResult.Fail("Geçmiş randevu düzenlenemez.");

        // Yeni seçilen hayvan da giriş yapan üyeye ait olmalı (IDOR koruması)
        if (!await db.Pets.AnyAsync(p => p.Id == input.PetId && p.OwnerId == ownerId))
            return ServiceResult.NotFoundResult("Evcil hayvan bulunamadı.");

        var start = input.StartTime.Value;
        start = start.AddTicks(-(start.Ticks % TimeSpan.TicksPerMinute));

        // Randevunun kendi eski saati çakışma hesabından hariç tutulur
        var slot = await availability.ValidateSlotAsync(input.VeterinarianId, input.ServiceId, start, id);
        if (!slot.Success) return slot;

        var service = await db.Services.AsNoTracking().FirstAsync(s => s.Id == input.ServiceId);
        var end = start.AddMinutes(service.DurationMinutes);

        var petBusy = await db.Appointments.AnyAsync(a => a.Id != id && a.PetId == input.PetId
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
            && start < a.EndTime && end > a.StartTime);
        if (petBusy)
            return ServiceResult.Fail("Bu evcil hayvanın aynı saatlerde başka bir randevusu var.");

        entity.PetId = input.PetId;
        entity.ServiceId = service.Id;
        entity.VeterinarianId = input.VeterinarianId;
        entity.StartTime = start;
        entity.EndTime = end;
        entity.DurationMinutes = service.DurationMinutes;
        entity.Price = service.Price;
        // Değişiklik sonrası hekimin yeniden onayı gerekir
        entity.Status = AppointmentStatus.Pending;

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(int id, string ownerId)
    {
        var entity = await db.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Randevu bulunamadı.");

        if (entity.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Fail("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
        if (entity.StartTime <= DateTime.Now)
            return ServiceResult.Fail("Geçmiş randevu iptal edilemez.");

        entity.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string ownerId)
    {
        var entity = await db.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Randevu bulunamadı.");

        if (entity.Status is not (AppointmentStatus.Pending or AppointmentStatus.Rejected or AppointmentStatus.Cancelled))
            return ServiceResult.Fail("Yalnızca bekleyen, reddedilen veya iptal edilmiş randevular silinebilir. Onaylı randevuyu önce iptal edin.");

        db.Appointments.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}