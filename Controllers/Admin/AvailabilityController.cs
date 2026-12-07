using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class AvailabilityController(
    IAvailabilityService availability,
    IVeterinarianService veterinarians) : Controller
{
    // id = hekim Id
    public async Task<IActionResult> Index(int id)
    {
        var model = await BuildModelAsync(id, new AvailabilityInputDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0)
        });
        return model == null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, [Bind(Prefix = "NewAvailability")] AvailabilityInputDto input)
    {
        if (ModelState.IsValid)
        {
            var result = await availability.AddAsync(id, input);
            if (result.NotFound) return NotFound();
            if (result.Success)
            {
                TempData["Success"] = "Müsaitlik aralığı eklendi.";
                return RedirectToAction(nameof(Index), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        var model = await BuildModelAsync(id, input);
        return model == null ? NotFound() : View("Index", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int availabilityId)
    {
        var result = await availability.DeleteAsync(availabilityId);
        if (result.NotFound) return NotFound();

        if (result.Success)
            TempData["Success"] = "Müsaitlik aralığı silindi.";
        else
            TempData["Error"] = result.Message;

        return RedirectToAction(nameof(Index), new { id });
    }

    private async Task<AvailabilityPageViewModel?> BuildModelAsync(int vetId, AvailabilityInputDto input)
    {
        var vet = await veterinarians.GetByIdAsync(vetId);
        if (vet == null) return null;

        return new AvailabilityPageViewModel
        {
            Veterinarian = vet,
            Availabilities = await availability.GetByVeterinarianAsync(vetId),
            NewAvailability = input
        };
    }
}