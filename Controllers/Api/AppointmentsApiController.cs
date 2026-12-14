using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[Authorize(Roles = Roles.Uye)]
[Route("api/appointments")]
public class AppointmentsApiController(IAppointmentService appointments) : ApiBaseController
{
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetMine() =>
        Ok(await appointments.GetMyAppointmentsAsync(UserId));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var dto = await appointments.GetByIdAsync(id, UserId);
        return dto == null
            ? NotFound(new ProblemDetails { Status = 404, Title = "Randevu bulunamadı." })
            : Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create(AppointmentInputDto input)
    {
        var result = await appointments.CreateAsync(UserId, input);
        if (!result.Success) return ErrorResponse(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }
}