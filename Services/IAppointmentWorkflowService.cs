using VetClinicSystem.DTOs;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services;

public interface IAppointmentWorkflowService
{
    Task<List<StaffAppointmentDto>> GetListAsync(string userId, bool isAdmin, AppointmentStatus? status);
    Task<StaffAppointmentDto?> GetByIdAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult> ApproveAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult> RejectAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult> CompleteAsync(int id, string veterinarianUserId, string? note);
}