using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class ServicesController(IServiceCatalogService services) : Controller
{
    public async Task<IActionResult> Index() => View(await services.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new ServiceInputDto());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceInputDto input)
    {
        if (!ModelState.IsValid) return View(input);

        var result = await services.CreateAsync(input);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(input);
        }

        TempData["Success"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var dto = await services.GetByIdAsync(id);
        if (dto == null) return NotFound();

        ViewData["ServiceId"] = id;
        return View(new ServiceInputDto
        {
            Name = dto.Name,
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceInputDto input)
    {
        ViewData["ServiceId"] = id;
        if (!ModelState.IsValid) return View(input);

        var result = await services.UpdateAsync(id, input);
        if (result.NotFound) return NotFound();
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(input);
        }

        TempData["Success"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var dto = await services.GetByIdAsync(id);
        return dto == null ? NotFound() : View(dto);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await services.DeleteAsync(id);
        if (result.NotFound) return NotFound();

        if (result.Success)
            TempData["Success"] = "Hizmet silindi.";
        else
            TempData["Error"] = result.Message;

        return RedirectToAction(nameof(Index));
    }
}