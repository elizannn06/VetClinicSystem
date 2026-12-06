using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class ServiceCatalogService(AppDbContext db) : IServiceCatalogService
{
    public async Task<List<ServiceDto>> GetAllAsync() =>
        await db.Services.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.Price))
            .ToListAsync();

    public async Task<ServiceDto?> GetByIdAsync(int id) =>
        await db.Services.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.Price))
            .FirstOrDefaultAsync();

    public async Task<ServiceResult<ServiceDto>> CreateAsync(ServiceInputDto input)
    {
        var name = input.Name.Trim();
        if (await db.Services.AnyAsync(s => s.Name == name))
            return ServiceResult<ServiceDto>.Fail("Bu isimde bir hizmet zaten var.");

        var entity = new Service { Name = name, DurationMinutes = input.DurationMinutes, Price = input.Price };
        db.Services.Add(entity);
        await db.SaveChangesAsync();

        return ServiceResult<ServiceDto>.Ok(new ServiceDto(entity.Id, entity.Name, entity.DurationMinutes, entity.Price));
    }

    public async Task<ServiceResult> UpdateAsync(int id, ServiceInputDto input)
    {
        var entity = await db.Services.FindAsync(id);
        if (entity == null) return ServiceResult.NotFoundResult("Hizmet bulunamadı.");

        var name = input.Name.Trim();
        if (await db.Services.AnyAsync(s => s.Name == name && s.Id != id))
            return ServiceResult.Fail("Bu isimde bir hizmet zaten var.");

        entity.Name = name;
        entity.DurationMinutes = input.DurationMinutes;
        entity.Price = input.Price;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await db.Services.FindAsync(id);
        if (entity == null) return ServiceResult.NotFoundResult("Hizmet bulunamadı.");

        if (await db.Appointments.AnyAsync(a => a.ServiceId == id))
            return ServiceResult.Fail("Bu hizmete ait randevular olduğu için silinemez.");

        db.Services.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}