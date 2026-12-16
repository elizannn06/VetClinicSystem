using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.Enums;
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

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await appointments.GetByIdAsync(id, UserId);
        if (appointment == null) return NotFound();

        var editable = appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Approved
                       && appointment.StartTime > DateTime.Now;
        if (!editable)
        {
            TempData["Error"] = "Bu randevu düzenlenemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentCreateViewModel
        {
            AppointmentId = id,
            Input = new AppointmentInputDto
            {
                PetId = appointment.PetId,
                ServiceId = appointment.ServiceId,
                VeterinarianId = appointment.VeterinarianId,
                StartTime = appointment.StartTime
            },
            Date = DateOnly.FromDateTime(appointment.StartTime)
        };
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentCreateViewModel model)
    {
        if (await appointments.GetByIdAsync(id, UserId) == null) return NotFound();

        model.AppointmentId = id;
        if (ModelState.IsValid)
        {
            var result = await appointments.UpdateAsync(id, UserId, model.Input);
            if (result.NotFound) return NotFound();
            if (result.Success)
            {
                TempData["Success"] = "Randevu güncellendi. Hekim onayı bekleniyor.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        await FillListsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await appointments.GetByIdAsync(id, UserId);
        return appointment == null ? NotFound() : View(appointment);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await appointments.DeleteAsync(id, UserId);
        if (result.NotFound) return NotFound();

        if (result.Success)
        {
            TempData["Success"] = "Randevu silindi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Slots(int serviceId, DateOnly date, int? appointmentId)
    {
        // Düzenlenen randevunun kendi saati yalnızca randevu üyeye aitse boş sayılır
        int? ignore = null;
        if (appointmentId.HasValue && await appointments.GetByIdAsync(appointmentId.Value, UserId) != null)
            ignore = appointmentId;

        var result = await availability.GetAvailableSlotsAsync(serviceId, date, ignore);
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