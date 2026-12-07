using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class AdminHomeController(
    IServiceCatalogService services,
    IVeterinarianService veterinarians,
    IClinicSettingsService clinicSettings) : Controller
{
    public async Task<IActionResult> Index()
    {
        var settings = await clinicSettings.GetAsync();

        var model = new AdminHomeViewModel
        {
            ClinicName = settings.Name,
            WorkingHours = $"{settings.OpenTime:HH\\:mm} - {settings.CloseTime:HH\\:mm}",
            ServiceCount = (await services.GetAllAsync()).Count,
            ActiveVeterinarianCount = (await veterinarians.GetAllAsync(onlyActive: true)).Count
        };
        return View(model);
    }
}