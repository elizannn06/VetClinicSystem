using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IAppointmentService
{
    Task<List<AppointmentDto>> GetMyAppointmentsAsync(string ownerId);
    Task<AppointmentDto?> GetByIdAsync(int id, string ownerId);
    Task<ServiceResult<List<AppointmentDto>>> GetCompletedByPetAsync(int petId, string ownerId);
    Task<ServiceResult<AppointmentDto>> CreateAsync(string ownerId, AppointmentInputDto input);
    Task<ServiceResult> UpdateAsync(int id, string ownerId, AppointmentInputDto input);
    Task<ServiceResult> CancelAsync(int id, string ownerId);
    Task<ServiceResult> DeleteAsync(int id, string ownerId);
}