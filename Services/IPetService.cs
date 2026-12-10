using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IPetService
{
    Task<List<PetDto>> GetMyPetsAsync(string ownerId);
    Task<PetDto?> GetByIdAsync(int id, string ownerId);
    Task<ServiceResult<PetDto>> CreateAsync(string ownerId, PetInputDto input, string? photoPath);
    Task<ServiceResult> UpdateAsync(int id, string ownerId, PetInputDto input, string? photoPath);
    Task<ServiceResult> DeleteAsync(int id, string ownerId);
}