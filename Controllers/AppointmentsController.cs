using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = Roles.Uye)]
public class AppointmentsController(
    IAppointmentService appointments,
    IAvailabilityService availability,
    IPetService pets,
    IServiceCatalogService services) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await appointments.GetMyAppointmentsAsync(UserId));

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await appointments.GetByIdAsync(id, UserId);
        return appointment == null ? NotFound() : View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var model = new AppointmentCreateViewModel
        {
            Input = new AppointmentInputDto { PetId = petId ?? 0 },
            Date = DateOnly.FromDateTime(DateTime.Today)
        };
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await appointments.CreateAsync(UserId, model.Input);
            if (result.Success)
            {
                TempData["Success"] = "Randevu talebiniz alındı. Onay bekleniyor.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        await FillListsAsync(model);
        return View(model);
    }

    // Randevu formundaki saat listesi için JSON döner
    [HttpGet]
    public async Task<IActionResult> Slots(int serviceId, DateOnly date)
    {
        var result = await availability.GetAvailableSlotsAsync(serviceId, date);
        return result.NotFound ? NotFound(result.Message) : Json(result.Data);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await appointments.CancelAsync(id, UserId);
        if (result.NotFound) return NotFound();

        if (result.Success)
            TempData["Success"] = "Randevu iptal edildi.";
        else
            TempData["Error"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    private async Task FillListsAsync(AppointmentCreateViewModel model)
    {
        model.Pets = await pets.GetMyPetsAsync(UserId);
        model.Services = await services.GetAllAsync();
    }
}