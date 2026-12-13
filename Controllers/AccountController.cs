using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers;

public class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user != null)
        {
            var result = await signInManager.PasswordSignInAsync(
                user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
                return await RedirectAfterLoginAsync(user, returnUrl);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Hesabınız kilitli. Lütfen yönetici ile iletişime geçin.");
                return View(model);
            }
        }

        ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim(),
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            var messages = result.Errors
                .Select(e => e.Code is "DuplicateUserName" or "DuplicateEmail"
                    ? "Bu e-posta ile zaten bir hesap var."
                    : e.Description)
                .Distinct();
            foreach (var message in messages)
                ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        // Rol formdan alınmaz; kayıt olan herkes yalnızca Üye olur
        await userManager.AddToRoleAsync(user, Roles.Uye);
        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Pets");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    private async Task<IActionResult> RedirectAfterLoginAsync(ApplicationUser user, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
            return RedirectToAction("Index", "AdminHome");

        if (await userManager.IsInRoleAsync(user, Roles.Veteriner))
            return RedirectToAction("Index", "VetPanel");

        if (await userManager.IsInRoleAsync(user, Roles.Uye))
            return RedirectToAction("Index", "Pets");

        return RedirectToAction("Index", "Home");
    }
}