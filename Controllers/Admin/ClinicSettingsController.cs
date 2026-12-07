using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class ClinicSettingsController(IClinicSettingsService clinicSettings) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Edit() => View(await clinicSettings.GetAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicSettingsDto input)
    {
        if (ModelState.IsValid)
        {
            var result = await clinicSettings.UpdateAsync(input);
            if (result.Success)
            {
                TempData["Success"] = "Klinik ayarları güncellendi.";
                return RedirectToAction(nameof(Edit));
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        return View(input);
    }
}