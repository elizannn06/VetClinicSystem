using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class PetService(AppDbContext db) : IPetService
{
    private static readonly Expression<Func<Pet, PetDto>> ToDto = p =>
        new PetDto(p.Id, p.Name, p.Species, p.Breed, p.BirthDate, p.Weight, p.PhotoPath);

    public async Task<List<PetDto>> GetMyPetsAsync(string ownerId) =>
        await db.Pets.AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .Select(ToDto)
            .ToListAsync();

    // Başkasının hayvanı için de "yok" döner; kaydın var olduğu bile belli edilmez
    public async Task<PetDto?> GetByIdAsync(int id, string ownerId) =>
        await db.Pets.AsNoTracking()
            .Where(p => p.Id == id && p.OwnerId == ownerId)
            .Select(ToDto)
            .FirstOrDefaultAsync();

    public async Task<ServiceResult<PetDto>> CreateAsync(string ownerId, PetInputDto input, string? photoPath)
    {
        var error = Validate(input);
        if (error != null) return ServiceResult<PetDto>.Fail(error);

        var entity = new Pet
        {
            OwnerId = ownerId,
            Name = input.Name.Trim(),
            Species = input.Species.Trim(),
            Breed = input.Breed?.Trim(),
            BirthDate = input.BirthDate,
            Weight = input.Weight,
            PhotoPath = photoPath
        };
        db.Pets.Add(entity);
        await db.SaveChangesAsync();

        return ServiceResult<PetDto>.Ok(new PetDto(
            entity.Id, entity.Name, entity.Species, entity.Breed, entity.BirthDate, entity.Weight, entity.PhotoPath));
    }

    public async Task<ServiceResult> UpdateAsync(int id, string ownerId, PetInputDto input, string? photoPath)
    {
        var entity = await db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Evcil hayvan bulunamadı.");

        var error = Validate(input);
        if (error != null) return ServiceResult.Fail(error);

        entity.Name = input.Name.Trim();
        entity.Species = input.Species.Trim();
        entity.Breed = input.Breed?.Trim();
        entity.BirthDate = input.BirthDate;
        entity.Weight = input.Weight;
        entity.PhotoPath = photoPath;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string ownerId)
    {
        var entity = await db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Evcil hayvan bulunamadı.");

        if (await db.Appointments.AnyAsync(a => a.PetId == id))
            return ServiceResult.Fail("Randevu geçmişi olan evcil hayvan silinemez.");

        db.Pets.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static string? Validate(PetInputDto input) =>
        input.BirthDate > DateOnly.FromDateTime(DateTime.Today)
            ? "Doğum tarihi gelecekte olamaz."
            : null;
}