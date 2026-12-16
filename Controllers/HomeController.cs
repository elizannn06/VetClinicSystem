using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public class HomeController(
    IClinicSettingsService clinicSettings,
    IServiceCatalogService services,
    IVeterinarianService veterinarians) : Controller
{
    private static readonly string[] DayNames =
        { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };

    public async Task<IActionResult> Index()
    {
        var settings = await clinicSettings.GetAsync();

        return View(new HomeViewModel
        {
            ClinicName = settings.Name,
            WorkingHours = $"{settings.OpenTime:HH\\:mm} - {settings.CloseTime:HH\\:mm}",
            // Pazartesi'den başlayarak sıralı gösterilir (Pazar = 0 sona alınır)
            WorkingDays = string.Join(", ", settings.WorkingDays
                .OrderBy(d => d == 0 ? 7 : d)
                .Select(d => DayNames[d])),
            Services = await services.GetAllAsync(),
            Veterinarians = await veterinarians.GetSummariesAsync(null)
        });
    }

    public IActionResult HttpStatus(int code) => View(code);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}