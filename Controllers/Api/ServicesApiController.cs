using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[Authorize]
[Route("api/services")]
public class ServicesApiController(IServiceCatalogService services) : ApiBaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetAll() => Ok(await services.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceDto>> GetById(int id)
    {
        var dto = await services.GetByIdAsync(id);
        return dto == null
            ? NotFound(new ProblemDetails { Status = 404, Title = "Hizmet bulunamadı." })
            : Ok(dto);
    }
}