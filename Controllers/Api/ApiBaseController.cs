using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
public abstract class ApiBaseController : ControllerBase
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    protected ActionResult ErrorResponse(ServiceResult result) =>
        result.NotFound
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = result.Message })
            : BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = result.Message });

    protected ActionResult BadRequestProblem(string message) =>
        BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = message });
}