using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IVaccinationService
{
    Task<ServiceResult<List<VaccinationDto>>> GetByPetAsync(int petId, string ownerId);
    Task<ServiceResult<VaccinationScheduleDto>> GetScheduleAsync(int petId, string ownerId);
    Task<VaccinationDto?> GetByIdAsync(int id, string ownerId);
    Task<ServiceResult<VaccinationDto>> CreateAsync(int petId, string ownerId, VaccinationInputDto input);
    Task<ServiceResult> UpdateAsync(int id, string ownerId, VaccinationInputDto input);
    Task<ServiceResult> DeleteAsync(int id, string ownerId);
}