using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using HelpDesk.Web.Services;
using HelpDesk.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Web.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<AccountController> logger) : Controller
{
    private const string GenericLoginError = "Nieprawidłowy adres e-mail lub hasło.";

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectAfterLoginAsync();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim();
        var user = await userManager.FindByEmailAsync(normalizedEmail);

        if (user is null || !user.IsActive)
        {
            logger.LogWarning(
                "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
                "LoginFailed",
                user?.Id ?? "unknown",
                user is null ? "NotFound" : "Inactive");

            ModelState.AddModelError(string.Empty, GenericLoginError);
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user.UserName!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation(
                "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
                "LoginSucceeded",
                user.Id,
                "Success");

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return await RedirectAfterLoginAsync(user);
        }

        if (result.IsLockedOut)
        {
            logger.LogWarning(
                "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
                "AccountLockedOut",
                user.Id,
                "LockedOut");
        }
        else
        {
            logger.LogWarning(
                "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
                "LoginFailed",
                user.Id,
                "InvalidPassword");
        }

        // WF-01 / PU-01: Zawsze ogólny komunikat bez ujawniania istnienia lub stanu konta
        ModelState.AddModelError(string.Empty, GenericLoginError);
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = userManager.GetUserId(User) ?? "unknown";
        await signInManager.SignOutAsync();

        logger.LogInformation(
            "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
            "Logout",
            userId,
            "Success");

        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Manage()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var roles = await userManager.GetRolesAsync(user);
        return View(new ChangePasswordViewModel
        {
            DisplayName = user.DisplayName,
            Email = user.Email ?? user.UserName ?? string.Empty,
            Roles = roles.OrderBy(r => r).ToList()
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(ChangePasswordViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var roles = await userManager.GetRolesAsync(user);
        model.DisplayName = user.DisplayName;
        model.Email = user.Email ?? user.UserName ?? string.Empty;
        model.Roles = roles.OrderBy(r => r).ToList();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            logger.LogWarning(
                "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
                "PasswordChange",
                user.Id,
                "Failed");

            foreach (var error in UserManagementService.TranslateIdentityErrors(result.Errors))
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);

        logger.LogInformation(
            "SecurityEvent={Event} UserId={UserId} Outcome={Outcome}",
            "PasswordChange",
            user.Id,
            "Success");

        TempData["SuccessMessage"] = "Hasło zostało pomyślnie zmienione.";
        return RedirectToAction(nameof(Manage));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectAfterLoginAsync(ApplicationUser? user = null)
    {
        user ??= await userManager.GetUserAsync(User);
        if (user is not null)
        {
            var roles = await userManager.GetRolesAsync(user);
            var isOnlyAdmin = roles.Contains(AppRoles.Admin)
                && !roles.Contains(AppRoles.Agent)
                && !roles.Contains(AppRoles.Requester);

            if (isOnlyAdmin)
            {
                return RedirectToAction("Index", "Admin");
            }
        }

        return RedirectToAction("Index", "Dashboard");
    }
}
