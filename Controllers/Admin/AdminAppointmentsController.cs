using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class AdminAppointmentsController(IAppointmentWorkflowService workflow) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(AppointmentStatus? status) =>
        View(new StaffAppointmentListViewModel
        {
            Items = await workflow.GetListAsync(UserId, isAdmin: true, status),
            Filter = status,
            ControllerName = "AdminAppointments"
        });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await workflow.ApproveAsync(id, UserId, isAdmin: true);
        if (result.NotFound) return NotFound();

        if (result.Success) TempData["Success"] = "Randevu onaylandı.";
        else TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await workflow.RejectAsync(id, UserId, isAdmin: true);
        if (result.NotFound) return NotFound();

        if (result.Success) TempData["Success"] = "Randevu reddedildi.";
        else TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}