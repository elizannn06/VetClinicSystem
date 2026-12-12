using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public class AppointmentWorkflowService(AppDbContext db) : IAppointmentWorkflowService
{
    private static readonly Expression<Func<Appointment, StaffAppointmentDto>> ToDto = a => new StaffAppointmentDto(
        a.Id, a.Pet!.Name, a.Pet!.Species, a.Pet!.Owner!.FullName,
        a.Service!.Name, a.Veterinarian!.FullName,
        a.StartTime, a.EndTime, a.DurationMinutes, a.Price,
        a.Status, a.ExaminationNote);

    // Yetki sınırı: Admin hepsini görür, veteriner yalnızca kendi hesabına bağlı hekimin randevularını
    private IQueryable<Appointment> Scope(string userId, bool isAdmin) =>
        isAdmin
            ? db.Appointments
            : db.Appointments.Where(a => a.Veterinarian!.ApplicationUserId == userId);

    public async Task<List<StaffAppointmentDto>> GetListAsync(string userId, bool isAdmin, AppointmentStatus? status)
    {
        var query = Scope(userId, isAdmin).AsNoTracking();
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query.OrderByDescending(a => a.StartTime).Select(ToDto).ToListAsync();
    }

    // Başkasının randevusu için de "yok" döner
    public async Task<StaffAppointmentDto?> GetByIdAsync(int id, string userId, bool isAdmin) =>
        await Scope(userId, isAdmin).AsNoTracking()
            .Where(a => a.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync();

    public Task<ServiceResult> ApproveAsync(int id, string userId, bool isAdmin) =>
        ChangeStatusAsync(id, userId, isAdmin, AppointmentStatus.Approved);

    public Task<ServiceResult> RejectAsync(int id, string userId, bool isAdmin) =>
        ChangeStatusAsync(id, userId, isAdmin, AppointmentStatus.Rejected);

    private async Task<ServiceResult> ChangeStatusAsync(int id, string userId, bool isAdmin, AppointmentStatus target)
    {
        var entity = await Scope(userId, isAdmin).FirstOrDefaultAsync(a => a.Id == id);
        if (entity == null) return ServiceResult.NotFoundResult("Randevu bulunamadı.");

        if (entity.Status != AppointmentStatus.Pending)
            return ServiceResult.Fail("Yalnızca bekleyen randevular onaylanabilir veya reddedilebilir.");

        if (target == AppointmentStatus.Approved && entity.StartTime <= DateTime.Now)
            return ServiceResult.Fail("Saati geçmiş randevu onaylanamaz.");

        entity.Status = target;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // Admin tamamlayamaz; yalnızca randevunun hekimi tamamlar ve not girer
    public async Task<ServiceResult> CompleteAsync(int id, string veterinarianUserId, string? note)
    {
        var entity = await Scope(veterinarianUserId, isAdmin: false).FirstOrDefaultAsync(a => a.Id == id);
        if (entity == null) return ServiceResult.NotFoundResult("Randevu bulunamadı.");

        // Tamamlanmış randevuda yalnızca not güncellenir
        if (entity.Status is not (AppointmentStatus.Approved or AppointmentStatus.Completed))
            return ServiceResult.Fail("Yalnızca onaylanmış randevular tamamlanabilir.");

        if (entity.StartTime > DateTime.Now)
            return ServiceResult.Fail("Randevu saati gelmeden tamamlanamaz.");

        var text = note?.Trim();
        if (string.IsNullOrEmpty(text))
            return ServiceResult.Fail("Muayene notu zorunludur.");

        entity.Status = AppointmentStatus.Completed;
        entity.ExaminationNote = text;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}