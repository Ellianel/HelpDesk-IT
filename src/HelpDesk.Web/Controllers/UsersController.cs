using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using HelpDesk.Web.Services;
using HelpDesk.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    UserManagementService userService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await db.Users
            .AsNoTracking()
            .OrderByDescending(u => u.IsActive)
            .ThenBy(u => u.DisplayName)
            .Select(u => new
            {
                u.Id,
                u.DisplayName,
                Email = u.Email ?? u.UserName ?? string.Empty,
                u.IsActive
            })
            .ToListAsync(cancellationToken);

        var openTicketCounts = await db.Tickets
            .AsNoTracking()
            .Where(t => t.AssignedToId != null && t.Status != TicketStatus.Resolved)
            .GroupBy(t => t.AssignedToId!)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var roleLookup = await (
            from ur in db.UserRoles.AsNoTracking()
            join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            select new { ur.UserId, RoleName = r.Name ?? string.Empty }
        ).ToListAsync(cancellationToken);

        var rolesByUser = roleLookup
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.RoleName).OrderBy(n => n).ToList());

        var items = users.Select(u => new UserListItemViewModel
        {
            Id = u.Id,
            DisplayName = u.DisplayName,
            Email = u.Email,
            IsActive = u.IsActive,
            Roles = rolesByUser.TryGetValue(u.Id, out var r) ? r : [],
            OpenAssignedTicketsCount = openTicketCounts.TryGetValue(u.Id, out var cnt) ? cnt : 0
        }).ToList();

        return View(items);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUserViewModel
        {
            IsActive = true,
            SelectedRoles = [AppRoles.Requester]
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var actorId = userManager.GetUserId(User) ?? "unknown";
        var result = await userService.CreateUserAsync(
            model.Email,
            model.DisplayName,
            model.InitialPassword,
            model.IsActive,
            model.SelectedRoles ?? [],
            actorId,
            cancellationToken);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var roles = await userManager.GetRolesAsync(user);
        var openCount = await db.Tickets
            .AsNoTracking()
            .CountAsync(t => t.AssignedToId == user.Id && t.Status != TicketStatus.Resolved, cancellationToken);

        return View(new EditUserViewModel
        {
            Id = user.Id,
            Email = user.Email ?? user.UserName ?? string.Empty,
            DisplayName = user.DisplayName,
            IsActive = user.IsActive,
            SelectedRoles = roles.ToList(),
            OpenAssignedTicketsCount = openCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, EditUserViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await userManager.FindByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        model.Email = existing.Email ?? existing.UserName ?? string.Empty;
        model.OpenAssignedTicketsCount = await db.Tickets
            .AsNoTracking()
            .CountAsync(t => t.AssignedToId == existing.Id && t.Status != TicketStatus.Resolved, cancellationToken);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var actorId = userManager.GetUserId(User) ?? "unknown";
        var result = await userService.UpdateUserAsync(
            id,
            model.DisplayName,
            model.IsActive,
            model.SelectedRoles ?? [],
            actorId,
            cancellationToken);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }
}
