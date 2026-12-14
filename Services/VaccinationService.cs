using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class VaccinationService(AppDbContext db) : IVaccinationService
{
    private static readonly Expression<Func<VaccinationRecord, VaccinationDto>> ToDto = v =>
        new VaccinationDto(v.Id, v.PetId, v.VaccineName, v.VaccinationDate, v.NextDoseDate);

    public async Task<ServiceResult<List<VaccinationDto>>> GetByPetAsync(int petId, string ownerId)
    {
        if (!await OwnsPetAsync(petId, ownerId))
            return ServiceResult<List<VaccinationDto>>.NotFoundResult("Evcil hayvan bulunamadı.");

        var list = await db.VaccinationRecords.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.VaccinationDate)
            .Select(ToDto)
            .ToListAsync();
        return ServiceResult<List<VaccinationDto>>.Ok(list);
    }
    public async Task<ServiceResult<VaccinationScheduleDto>> GetScheduleAsync(int petId, string ownerId)
    {
        var pet = await db.Pets.AsNoTracking()
            .Where(p => p.Id == petId && p.OwnerId == ownerId)
            .Select(p => new { p.Id, p.Name })
            .FirstOrDefaultAsync();
        if (pet == null)
            return ServiceResult<VaccinationScheduleDto>.NotFoundResult("Evcil hayvan bulunamadı.");

        var history = await db.VaccinationRecords.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.VaccinationDate)
            .Select(ToDto)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var upcomingRecords = await db.VaccinationRecords.AsNoTracking()
            .Where(v => v.PetId == petId && v.NextDoseDate != null && v.NextDoseDate >= today)
            .OrderBy(v => v.NextDoseDate)
            .Select(v => new { v.Id, v.VaccineName, NextDoseDate = v.NextDoseDate!.Value })
            .ToListAsync();

        var upcoming = upcomingRecords
            .Select(v => new UpcomingVaccinationDto(v.Id, v.VaccineName, v.NextDoseDate, v.NextDoseDate.DayNumber - today.DayNumber))
            .ToList();

        return ServiceResult<VaccinationScheduleDto>.Ok(new VaccinationScheduleDto(pet.Id, pet.Name, history, upcoming));
    }
    public async Task<VaccinationDto?> GetByIdAsync(int id, string ownerId) =>
        await db.VaccinationRecords.AsNoTracking()
            .Where(v => v.Id == id && v.Pet!.OwnerId == ownerId)
            .Select(ToDto)
            .FirstOrDefaultAsync();

    public async Task<ServiceResult<VaccinationDto>> CreateAsync(int petId, string ownerId, VaccinationInputDto input)
    {
        if (!await OwnsPetAsync(petId, ownerId))
            return ServiceResult<VaccinationDto>.NotFoundResult("Evcil hayvan bulunamadı.");

        var error = Validate(input);
        if (error != null) return ServiceResult<VaccinationDto>.Fail(error);

        var entity = new VaccinationRecord
        {
            PetId = petId,
            VaccineName = input.VaccineName.Trim(),
            VaccinationDate = input.VaccinationDate,
            NextDoseDate = input.NextDoseDate
        };
        db.VaccinationRecords.Add(entity);
        await db.SaveChangesAsync();

        return ServiceResult<VaccinationDto>.Ok(new VaccinationDto(
            entity.Id, entity.PetId, entity.VaccineName, entity.VaccinationDate, entity.NextDoseDate));
    }

    public async Task<ServiceResult> UpdateAsync(int id, string ownerId, VaccinationInputDto input)
    {
        var entity = await db.VaccinationRecords
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Aşı kaydı bulunamadı.");

        var error = Validate(input);
        if (error != null) return ServiceResult.Fail(error);

        entity.VaccineName = input.VaccineName.Trim();
        entity.VaccinationDate = input.VaccinationDate;
        entity.NextDoseDate = input.NextDoseDate;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string ownerId)
    {
        var entity = await db.VaccinationRecords
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == ownerId);
        if (entity == null) return ServiceResult.NotFoundResult("Aşı kaydı bulunamadı.");

        db.VaccinationRecords.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private Task<bool> OwnsPetAsync(int petId, string ownerId) =>
        db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == ownerId);

    private static string? Validate(VaccinationInputDto input)
    {
        if (input.VaccinationDate > DateOnly.FromDateTime(DateTime.Today))
            return "Aşı tarihi gelecekte olamaz.";
        if (input.NextDoseDate.HasValue && input.NextDoseDate <= input.VaccinationDate)
            return "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.";
        return null;
    }
}