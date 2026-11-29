using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using HelpDesk.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CategoriesController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vm = await BuildIndexViewModelAsync(new CategoryFormViewModel(), cancellationToken);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(Prefix = "NewCategory")] CategoryFormViewModel model,
        CancellationToken cancellationToken)
    {
        model.Name = (model.Name ?? string.Empty).Trim();
        ModelState.Clear();
        TryValidateModel(model, prefix: "NewCategory");

        if (ModelState.IsValid)
        {
            var normalized = Category.Normalize(model.Name);
            var duplicate = await db.Categories
                .AnyAsync(c => c.NormalizedName == normalized, cancellationToken);

            if (duplicate)
            {
                ModelState.AddModelError("NewCategory.Name", "Kategoria o tej nazwie już istnieje.");
            }
            else
            {
                db.Categories.Add(new Category
                {
                    Name = model.Name,
                    NormalizedName = normalized,
                    IsActive = true
                });

                await db.SaveChangesAsync(cancellationToken);
                TempData["SuccessMessage"] = $"Dodano kategorię „{model.Name}”.";
                return RedirectToAction(nameof(Index));
            }
        }

        var vm = await BuildIndexViewModelAsync(model, cancellationToken);
        return View(nameof(Index), vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            return NotFound();
        }

        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        model.Name = (model.Name ?? string.Empty).Trim();
        ModelState.Clear();
        TryValidateModel(model);

        if (ModelState.IsValid)
        {
            var normalized = Category.Normalize(model.Name);
            var duplicate = await db.Categories
                .AnyAsync(c => c.NormalizedName == normalized && c.Id != id, cancellationToken);

            if (duplicate)
            {
                ModelState.AddModelError(nameof(model.Name), "Inna kategoria o tej nazwie już istnieje.");
            }
            else
            {
                category.Name = model.Name;
                category.NormalizedName = normalized;
                await db.SaveChangesAsync(cancellationToken);

                TempData["SuccessMessage"] = $"Zaktualizowano nazwę kategorii na „{category.Name}”.";
                return RedirectToAction(nameof(Index));
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        category.IsActive = !category.IsActive;
        await db.SaveChangesAsync(cancellationToken);

        TempData["SuccessMessage"] = category.IsActive
            ? $"Przywrócono aktywność kategorii „{category.Name}”."
            : $"Dezaktywowano kategorię „{category.Name}”. Pozostaje widoczna w istniejących zgłoszeniach.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<CategoriesIndexViewModel> BuildIndexViewModelAsync(
        CategoryFormViewModel newCategory,
        CancellationToken cancellationToken)
    {
        var items = await db.Categories
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                IsActive = c.IsActive,
                TicketsCount = c.Tickets.Count
            })
            .ToListAsync(cancellationToken);

        return new CategoriesIndexViewModel
        {
            Categories = items,
            NewCategory = newCategory
        };
    }
}
