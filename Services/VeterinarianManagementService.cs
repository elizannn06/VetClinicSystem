using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class VeterinarianManagementService(AppDbContext db, UserManager<ApplicationUser> userManager) : IVeterinarianService
{
    private IQueryable<Veterinarian> Query() =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service);

    private static VeterinarianDto ToDto(Veterinarian v) => new(
        v.Id,
        v.FullName,
        v.ApplicationUser?.Email ?? string.Empty,
        v.Specialties,
        v.IsActive,
        v.VeterinarianServices.Select(vs => vs.ServiceId).ToList(),
        v.VeterinarianServices.Select(vs => vs.Service!.Name).OrderBy(n => n).ToList());

    public async Task<List<VeterinarianDto>> GetAllAsync(bool onlyActive = false)
    {
        var query = Query();
        if (onlyActive) query = query.Where(v => v.IsActive);
        var list = await query.OrderBy(v => v.FullName).ToListAsync();
        return list.Select(ToDto).ToList();
    }

    public async Task<VeterinarianDto?> GetByIdAsync(int id)
    {
        var vet = await Query().FirstOrDefaultAsync(v => v.Id == id);
        return vet == null ? null : ToDto(vet);
    }
    public async Task<List<VeterinarianSummaryDto>> GetSummariesAsync(int? serviceId)
    {
        var query = db.Veterinarians.AsNoTracking().Where(v => v.IsActive);

        if (serviceId.HasValue)
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));

        var list = await query
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                v.Id,
                v.FullName,
                v.Specialties,
                Services = v.VeterinarianServices.Select(vs => vs.Service!.Name).ToList()
            })
            .ToListAsync();

        return list
            .Select(v => new VeterinarianSummaryDto(v.Id, v.FullName, v.Specialties, v.Services.OrderBy(n => n).ToList()))
            .ToList();
    }
    public async Task<ServiceResult<VeterinarianDto>> CreateAsync(VeterinarianInputDto input)
    {
        if (string.IsNullOrWhiteSpace(input.Password))
            return ServiceResult<VeterinarianDto>.Fail("Parola zorunludur.");

        var serviceIds = input.ServiceIds.Distinct().ToList();
        if (!await ServicesExistAsync(serviceIds))
            return ServiceResult<VeterinarianDto>.Fail("Seçilen hizmetlerden biri bulunamadı.");

        var user = new ApplicationUser
        {
            UserName = input.Email,
            Email = input.Email,
            FullName = input.FullName,
            EmailConfirmed = true
        };
        var created = await userManager.CreateAsync(user, input.Password);
        if (!created.Succeeded)
            return ServiceResult<VeterinarianDto>.Fail(string.Join(" ", created.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, Roles.Veteriner);

        var vet = new Veterinarian
        {
            ApplicationUserId = user.Id,
            FullName = input.FullName,
            Specialties = input.Specialties,
            VeterinarianServices = serviceIds.Select(id => new VeterinarianService { ServiceId = id }).ToList()
        };
        db.Veterinarians.Add(vet);

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            // Hekim kaydı başarısızsa yetim kalan kullanıcı hesabı geri silinir
            await userManager.DeleteAsync(user);
            throw;
        }

        return ServiceResult<VeterinarianDto>.Ok((await GetByIdAsync(vet.Id))!);
    }

    public async Task<ServiceResult> UpdateAsync(int id, VeterinarianInputDto input)
    {
        var vet = await db.Veterinarians
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return ServiceResult.NotFoundResult("Hekim bulunamadı.");

        var wanted = input.ServiceIds.Distinct().ToList();
        if (!await ServicesExistAsync(wanted))
            return ServiceResult.Fail("Seçilen hizmetlerden biri bulunamadı.");

        var statusChanged = vet.IsActive != input.IsActive;
        vet.FullName = input.FullName;
        vet.Specialties = input.Specialties;
        vet.IsActive = input.IsActive;
        vet.ApplicationUser!.FullName = input.FullName;

        // Bileşik anahtarlı tabloda sil-ekle çakışmasın diye yalnızca fark uygulanır
        var toRemove = vet.VeterinarianServices.Where(vs => !wanted.Contains(vs.ServiceId)).ToList();
        db.VeterinarianServices.RemoveRange(toRemove);
        var existing = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToHashSet();
        foreach (var serviceId in wanted.Where(w => !existing.Contains(w)))
            vet.VeterinarianServices.Add(new VeterinarianService { ServiceId = serviceId });

        await db.SaveChangesAsync();

        if (statusChanged)
            await SetLoginLockAsync(vet.ApplicationUser, !vet.IsActive);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var vet = await db.Veterinarians.Include(v => v.ApplicationUser).FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return ServiceResult.NotFoundResult("Hekim bulunamadı.");

        if (await db.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            vet.IsActive = false;
            await db.SaveChangesAsync();
            await SetLoginLockAsync(vet.ApplicationUser!, true);
            return ServiceResult.Ok("Hekimin randevu geçmişi olduğu için silinmedi, pasife alındı.");
        }

        var user = vet.ApplicationUser!;
        db.Veterinarians.Remove(vet);
        await db.SaveChangesAsync();
        await userManager.DeleteAsync(user);
        return ServiceResult.Ok();
    }

    private async Task<bool> ServicesExistAsync(List<int> ids) =>
        await db.Services.CountAsync(s => ids.Contains(s.Id)) == ids.Count;

    private Task SetLoginLockAsync(ApplicationUser user, bool locked) =>
        userManager.SetLockoutEndDateAsync(user, locked ? DateTimeOffset.MaxValue : null);
}