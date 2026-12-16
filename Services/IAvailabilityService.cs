using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IAvailabilityService
{
    Task<List<AvailabilityDto>> GetByVeterinarianAsync(int veterinarianId);
    Task<ServiceResult<AvailabilityDto>> AddAsync(int veterinarianId, AvailabilityInputDto input);
    Task<ServiceResult> DeleteAsync(int availabilityId);
    Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? ignoreAppointmentId = null);
    Task<ServiceResult<List<AvailableVeterinarianDto>>> GetAvailableVeterinariansAsync(int serviceId, DateOnly date);
    Task<ServiceResult> ValidateSlotAsync(int veterinarianId, int serviceId, DateTime start, int? ignoreAppointmentId = null);
}