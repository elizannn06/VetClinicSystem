using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[Authorize]
[Route("api/veterinarians")]
public class VeterinariansApiController(
    IVeterinarianService veterinarians,
    IAvailabilityService availability) : ApiBaseController
{
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianSummaryDto>>> GetAll([FromQuery] int? serviceId) =>
        Ok(await veterinarians.GetSummariesAsync(serviceId));

    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableVeterinarianDto>>> GetAvailable(
        [FromQuery] int serviceId, [FromQuery] DateOnly date)
    {
        if (serviceId <= 0) return BadRequestProblem("serviceId zorunludur.");
        if (date == default) return BadRequestProblem("date zorunludur (yyyy-MM-dd).");
        if (date < DateOnly.FromDateTime(DateTime.Today)) return BadRequestProblem("Geçmiş bir tarih seçilemez.");

        var result = await availability.GetAvailableVeterinariansAsync(serviceId, date);
        return result.Success ? Ok(result.Data) : ErrorResponse(result);
    }
}