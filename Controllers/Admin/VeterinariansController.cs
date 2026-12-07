using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class VeterinariansController(
    IVeterinarianService veterinarians,
    IServiceCatalogService services) : Controller
{
    public async Task<IActionResult> Index() => View(await veterinarians.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View(new VeterinarianFormViewModel { AllServices = await services.GetAllAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Input.Password))
            ModelState.AddModelError("Input.Password", "Parola zorunludur.");

        if (ModelState.IsValid)
        {
            var result = await veterinarians.CreateAsync(model.Input);
            if (result.Success)
            {
                TempData["Success"] = "Hekim eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        model.AllServices = await services.GetAllAsync();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var dto = await veterinarians.GetByIdAsync(id);
        if (dto == null) return NotFound();

        ViewData["VeterinarianId"] = id;
        return View(new VeterinarianFormViewModel
        {
            Input = new VeterinarianInputDto
            {
                FullName = dto.FullName,
                Email = dto.Email,
                Specialties = dto.Specialties,
                IsActive = dto.IsActive,
                ServiceIds = dto.ServiceIds
            },
            AllServices = await services.GetAllAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        ViewData["VeterinarianId"] = id;

        if (ModelState.IsValid)
        {
            var result = await veterinarians.UpdateAsync(id, model.Input);
            if (result.NotFound) return NotFound();
            if (result.Success)
            {
                TempData["Success"] = "Hekim güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        model.AllServices = await services.GetAllAsync();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var dto = await veterinarians.GetByIdAsync(id);
        return dto == null ? NotFound() : View(dto);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await veterinarians.DeleteAsync(id);
        if (result.NotFound) return NotFound();

        if (result.Success)
            TempData["Success"] = result.Message ?? "Hekim silindi.";
        else
            TempData["Error"] = result.Message;

        return RedirectToAction(nameof(Index));
    }
}