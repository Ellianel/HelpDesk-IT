using HelpDesk.Web.Data;
using HelpDesk.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["UsersCount"] = await db.Users.CountAsync(cancellationToken);
        ViewData["ActiveCategoriesCount"] = await db.Categories.CountAsync(c => c.IsActive, cancellationToken);
        return View();
    }
}
