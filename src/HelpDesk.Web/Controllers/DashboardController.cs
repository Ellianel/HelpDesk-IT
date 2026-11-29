using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using HelpDesk.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Controllers;

[Authorize]
public class DashboardController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = await userManager.GetRolesAsync(user);
        var isAgent = roles.Contains(AppRoles.Agent);
        var isRequester = roles.Contains(AppRoles.Requester);

        // Sama rola Administrator nie daje odczytu treści ani statystyk zgłoszeń (sekcja 2.4)
        if (!isAgent && !isRequester && roles.Contains(AppRoles.Admin))
        {
            return RedirectToAction("Index", "Admin");
        }

        IQueryable<Ticket> query = db.Tickets.AsNoTracking();
        if (!isAgent)
        {
            query = query.Where(t => t.CreatedById == user.Id);
        }

        var grouped = await query
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var vm = new DashboardViewModel
        {
            DisplayName = user.DisplayName,
            Roles = roles.ToList(),
            IsAllOrganizationScope = isAgent,
            NewCount = grouped.FirstOrDefault(x => x.Status == TicketStatus.New)?.Count ?? 0,
            InProgressCount = grouped.FirstOrDefault(x => x.Status == TicketStatus.InProgress)?.Count ?? 0,
            ResolvedCount = grouped.FirstOrDefault(x => x.Status == TicketStatus.Resolved)?.Count ?? 0
        };

        return View(vm);
    }
}
