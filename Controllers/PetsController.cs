using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = Roles.Uye)]
public class PetsController(
    IPetService pets,
    IVaccinationService vaccinations,
    IAppointmentService appointments,
    PhotoStorage photos) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await pets.GetMyPetsAsync(UserId));

    public async Task<IActionResult> Details(int id)
    {
        var pet = await pets.GetByIdAsync(id, UserId);
        if (pet == null) return NotFound();

        var vaccinationResult = await vaccinations.GetByPetAsync(id, UserId);
        var examinationResult = await appointments.GetCompletedByPetAsync(id, UserId);
        return View(new PetDetailsViewModel
        {
            Pet = pet,
            Vaccinations = vaccinationResult.Data ?? new(),
            Examinations = examinationResult.Data ?? new()
        });
    }

    [HttpGet]
    public IActionResult Create() =>
        View(new PetInputDto { BirthDate = DateOnly.FromDateTime(DateTime.Today) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetInputDto input, IFormFile? photo)
    {
        if (!ModelState.IsValid) return View(input);

        string? photoPath = null;
        if (photo is { Length: > 0 })
        {
            var saved = await photos.SaveAsync(photo);
            if (!saved.Success)
            {
                ModelState.AddModelError(string.Empty, saved.Message!);
                return View(input);
            }
            photoPath = saved.Data;
        }

        var result = await pets.CreateAsync(UserId, input, photoPath);
        if (!result.Success)
        {
            photos.Delete(photoPath);
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(input);
        }

        TempData["Success"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await pets.GetByIdAsync(id, UserId);
        if (pet == null) return NotFound();

        ViewData["PetId"] = id;
        ViewData["PhotoPath"] = pet.PhotoPath;
        return View(new PetInputDto
        {
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            Weight = pet.Weight
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetInputDto input, IFormFile? photo)
    {
        var existing = await pets.GetByIdAsync(id, UserId);
        if (existing == null) return NotFound();

        ViewData["PetId"] = id;
        ViewData["PhotoPath"] = existing.PhotoPath;
        if (!ModelState.IsValid) return View(input);

        string? newPhotoPath = null;
        if (photo is { Length: > 0 })
        {
            var saved = await photos.SaveAsync(photo);
            if (!saved.Success)
            {
                ModelState.AddModelError(string.Empty, saved.Message!);
                return View(input);
            }
            newPhotoPath = saved.Data;
        }

        var result = await pets.UpdateAsync(id, UserId, input, newPhotoPath ?? existing.PhotoPath);
        if (!result.Success)
        {
            photos.Delete(newPhotoPath);
            if (result.NotFound) return NotFound();
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(input);
        }

        if (newPhotoPath != null) photos.Delete(existing.PhotoPath);

        TempData["Success"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await pets.GetByIdAsync(id, UserId);
        return pet == null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await pets.GetByIdAsync(id, UserId);
        if (pet == null) return NotFound();

        var result = await pets.DeleteAsync(id, UserId);
        if (result.Success)
        {
            photos.Delete(pet.PhotoPath);
            TempData["Success"] = "Evcil hayvan silindi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}