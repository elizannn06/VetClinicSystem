using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IClinicSettingsService
{
    Task<ClinicSettingsDto> GetAsync();
    Task<ServiceResult> UpdateAsync(ClinicSettingsDto input);
}