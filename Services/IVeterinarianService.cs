using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IVeterinarianService
{
    Task<List<VeterinarianDto>> GetAllAsync(bool onlyActive = false);
    Task<List<VeterinarianSummaryDto>> GetSummariesAsync(int? serviceId);
    Task<VeterinarianDto?> GetByIdAsync(int id);
    Task<ServiceResult<VeterinarianDto>> CreateAsync(VeterinarianInputDto input);
    Task<ServiceResult> UpdateAsync(int id, VeterinarianInputDto input);
    Task<ServiceResult> DeleteAsync(int id);
}