using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[Authorize(Roles = Roles.Admin)]
[Route("api/reports")]
public class ReportsApiController(IReportService reports) : ApiBaseController
{
    [HttpGet("services")]
    public async Task<ActionResult<ServiceReportDto>> GetServiceReport(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var result = await reports.GetServiceReportAsync(from, to);
        return result.Success ? Ok(result.Data) : ErrorResponse(result);
    }
}