using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[Authorize(Roles = Roles.Uye)]
[Route("api/pets")]
public class PetsApiController(IPetService pets, IVaccinationService vaccinations) : ApiBaseController
{
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetMine() => Ok(await pets.GetMyPetsAsync(UserId));

    [HttpGet("{petId:int}/vaccinations")]
    public async Task<ActionResult<VaccinationScheduleDto>> GetVaccinations(int petId)
    {
        var result = await vaccinations.GetScheduleAsync(petId, UserId);
        return result.Success ? Ok(result.Data) : ErrorResponse(result);
    }
}