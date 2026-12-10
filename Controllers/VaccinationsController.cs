using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = Roles.Uye)]
public class VaccinationsController(
    IVaccinationService vaccinations,
    IPetService pets) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await pets.GetByIdAsync(petId, UserId);
        if (pet == null) return NotFound();

        ViewData["PetId"] = petId;
        ViewData["PetName"] = pet.Name;
        return View(new VaccinationInputDto { VaccinationDate = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId, VaccinationInputDto input)
    {
        var pet = await pets.GetByIdAsync(petId, UserId);
        if (pet == null) return NotFound();

        ViewData["PetId"] = petId;
        ViewData["PetName"] = pet.Name;
        if (!ModelState.IsValid) return View(input);

        var result = await vaccinations.CreateAsync(petId, UserId, input);
        if (result.NotFound) return NotFound();
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(input);
        }

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await vaccinations.GetByIdAsync(id, UserId);
        if (record == null) return NotFound();

        ViewData["PetId"] = record.PetId;
        ViewData["VaccinationId"] = id;
        return View(new VaccinationInputDto
        {
            VaccineName = record.VaccineName,
            VaccinationDate = record.VaccinationDate,
            NextDoseDate = record.NextDoseDate
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationInputDto input)
    {
        var record = await vaccinations.GetByIdAsync(id, UserId);
        if (record == null) return NotFound();

        ViewData["PetId"] = record.PetId;
        ViewData["VaccinationId"] = id;
        if (!ModelState.IsValid) return View(input);

        var result = await vaccinations.UpdateAsync(id, UserId, input);
        if (result.NotFound) return NotFound();
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(input);
        }

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = record.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await vaccinations.GetByIdAsync(id, UserId);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await vaccinations.GetByIdAsync(id, UserId);
        if (record == null) return NotFound();

        var result = await vaccinations.DeleteAsync(id, UserId);
        if (result.Success)
            TempData["Success"] = "Aşı kaydı silindi.";
        else
            TempData["Error"] = result.Message;

        return RedirectToAction("Details", "Pets", new { id = record.PetId });
    }
}