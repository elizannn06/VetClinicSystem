using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = Roles.Veteriner)]
public class VetPanelController(IAppointmentWorkflowService workflow) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(AppointmentStatus? status) =>
        View(new StaffAppointmentListViewModel
        {
            Items = await workflow.GetListAsync(UserId, isAdmin: false, status),
            Filter = status,
            ControllerName = "VetPanel"
        });

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await workflow.GetByIdAsync(id, UserId, isAdmin: false);
        if (appointment == null) return NotFound();

        return View(new VetAppointmentDetailsViewModel
        {
            Appointment = appointment,
            Note = new ExaminationNoteInputDto { Text = appointment.ExaminationNote ?? string.Empty }
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await workflow.ApproveAsync(id, UserId, isAdmin: false);
        if (result.NotFound) return NotFound();

        if (result.Success) TempData["Success"] = "Randevu onaylandı.";
        else TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await workflow.RejectAsync(id, UserId, isAdmin: false);
        if (result.NotFound) return NotFound();

        if (result.Success) TempData["Success"] = "Randevu reddedildi.";
        else TempData["Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, [Bind(Prefix = "Note")] ExaminationNoteInputDto input)
    {
        if (ModelState.IsValid)
        {
            var result = await workflow.CompleteAsync(id, UserId, input.Text);
            if (result.NotFound) return NotFound();
            if (result.Success)
            {
                TempData["Success"] = "Muayene notu kaydedildi, randevu tamamlandı.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        var appointment = await workflow.GetByIdAsync(id, UserId, isAdmin: false);
        if (appointment == null) return NotFound();

        return View("Details", new VetAppointmentDetailsViewModel { Appointment = appointment, Note = input });
    }
}