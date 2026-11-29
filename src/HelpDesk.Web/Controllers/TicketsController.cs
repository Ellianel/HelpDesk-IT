using HelpDesk.Web.Data;
using HelpDesk.Web.Models;
using HelpDesk.Web.Security;
using HelpDesk.Web.Services;
using HelpDesk.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Web.Controllers;

// Sekcja 2.4: Sama rola Administrator nie daje dostępu do treści zgłoszeń
[Authorize(Roles = $"{AppRoles.Requester},{AppRoles.Agent}")]
public class TicketsController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    TicketWorkflowService workflow) : Controller
{
    private const int DefaultPageSize = 20;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q = null,
        TicketStatus? status = null,
        TicketPriority? priority = null,
        int? categoryId = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var isAgent = User.IsInRole(AppRoles.Agent);
        var canCreate = User.IsInRole(AppRoles.Requester);

        // WN-02 / WF-05 / WF-06: Najpierw twarde ograniczenie uprawnień (filtry nigdy nie omijają izolacji)
        IQueryable<Ticket> query = db.Tickets.AsNoTracking();
        if (!isAgent)
        {
            query = query.Where(t => t.CreatedById == userId);
        }

        var trimmedQuery = q?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmedQuery))
        {
            var idCandidate = trimmedQuery.TrimStart('#');
            if (int.TryParse(idCandidate, out var ticketNumber))
            {
                query = query.Where(t => t.Id == ticketNumber || t.Title.Contains(trimmedQuery));
            }
            else
            {
                query = query.Where(t => t.Title.Contains(trimmedQuery));
            }
        }

        if (status.HasValue && Enum.IsDefined(status.Value))
        {
            query = query.Where(t => t.Status == status.Value);
        }
        else
        {
            status = null;
        }

        if (priority.HasValue && Enum.IsDefined(priority.Value))
        {
            query = query.Where(t => t.Priority == priority.Value);
        }
        else
        {
            priority = null;
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }
        else
        {
            categoryId = null;
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)DefaultPageSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((safePage - 1) * DefaultPageSize)
            .Take(DefaultPageSize)
            .Select(t => new TicketListItemViewModel
            {
                Id = t.Id,
                Title = t.Title,
                CategoryName = t.Category.Name,
                CategoryIsActive = t.Category.IsActive,
                Priority = t.Priority,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                CreatedByName = t.CreatedBy.DisplayName,
                AssignedToName = t.AssignedTo != null ? t.AssignedTo.DisplayName : null
            })
            .ToListAsync(cancellationToken);

        var categoryOptions = await db.Categories
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.IsActive ? c.Name : $"{c.Name} (nieaktywna)",
                Selected = categoryId.HasValue && c.Id == categoryId.Value
            })
            .ToListAsync(cancellationToken);

        var vm = new TicketListViewModel
        {
            Items = items,
            SearchQuery = trimmedQuery,
            StatusFilter = status,
            PriorityFilter = priority,
            CategoryFilter = categoryId,
            Page = safePage,
            TotalPages = totalPages,
            TotalCount = totalCount,
            PageSize = DefaultPageSize,
            IsAllOrganizationScope = isAgent,
            CanCreateTicket = canCreate,
            CategoryOptions = categoryOptions
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Requester)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var vm = new CreateTicketViewModel
        {
            Priority = TicketPriority.Medium,
            ActiveCategories = await GetActiveCategoryOptionsAsync(null, cancellationToken)
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Requester)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketViewModel model, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        model.Title = (model.Title ?? string.Empty).Trim();
        model.Description = (model.Description ?? string.Empty).Trim();

        ModelState.Clear();
        TryValidateModel(model);

        if (!Enum.IsDefined(model.Priority))
        {
            ModelState.AddModelError(nameof(model.Priority), "Wybrano nieprawidłowy priorytet.");
        }

        if (model.CategoryId.HasValue)
        {
            var categoryActive = await db.Categories
                .AsNoTracking()
                .AnyAsync(c => c.Id == model.CategoryId.Value && c.IsActive, cancellationToken);

            if (!categoryActive)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Wybrana kategoria jest nieaktywna lub nie istnieje. Wybierz aktywną kategorię.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.ActiveCategories = await GetActiveCategoryOptionsAsync(model.CategoryId, cancellationToken);
            return View(model);
        }

        var now = DateTimeOffset.UtcNow;

        // WF-04 / WF-11: Autor, status i czasy zawsze ustalane po stronie serwera
        var ticket = new Ticket
        {
            Title = model.Title,
            Description = model.Description,
            CategoryId = model.CategoryId!.Value,
            Priority = model.Priority,
            Status = TicketStatus.New,
            CreatedById = userId,
            AssignedToId = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);

        TempData["SuccessMessage"] = $"Utworzono zgłoszenie #{ticket.Id}.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var vm = await BuildDetailsViewModelAsync(
            id,
            userId,
            User.IsInRole(AppRoles.Agent),
            commentDraft: null,
            resolutionDraft: null,
            cancellationToken);

        if (vm is null)
        {
            return NotFound();
        }

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Agent)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Claim(int id, string? rowVersion, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var expectedVersion = DecodeRowVersion(rowVersion);
        var result = await workflow.ClaimTicketAsync(id, userId, expectedVersion, cancellationToken);

        if (result.Outcome == WorkflowOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, string? commentBody, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var isAgent = User.IsInRole(AppRoles.Agent);
        var result = await workflow.AddCommentAsync(id, userId, isAgent, commentBody, cancellationToken);

        if (result.Outcome == WorkflowOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == WorkflowOutcome.ValidationError)
        {
            var vm = await BuildDetailsViewModelAsync(
                id,
                userId,
                isAgent,
                commentDraft: commentBody,
                resolutionDraft: null,
                cancellationToken);

            if (vm is null)
            {
                return NotFound();
            }

            ModelState.AddModelError("commentBody", result.Message);
            return View(nameof(Details), vm);
        }

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Agent)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(
        int id,
        string? rowVersion,
        string? resolution,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var expectedVersion = DecodeRowVersion(rowVersion);
        var result = await workflow.ResolveTicketAsync(id, userId, expectedVersion, resolution, cancellationToken);

        if (result.Outcome == WorkflowOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == WorkflowOutcome.ValidationError)
        {
            var vm = await BuildDetailsViewModelAsync(
                id,
                userId,
                isAgent: true,
                commentDraft: null,
                resolutionDraft: resolution,
                cancellationToken);

            if (vm is null)
            {
                return NotFound();
            }

            ModelState.AddModelError("resolution", result.Message);
            return View(nameof(Details), vm);
        }

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<TicketDetailsViewModel?> BuildDetailsViewModelAsync(
        int id,
        string userId,
        bool isAgent,
        string? commentDraft,
        string? resolutionDraft,
        CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Include(t => t.Comments.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id))
                .ThenInclude(c => c.Author)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        // PU-03 / WF-07 / WN-02: Cudze ID zwraca 404 bez ujawniania istnienia zgłoszenia
        if (ticket is null || (!isAgent && ticket.CreatedById != userId))
        {
            return null;
        }

        return new TicketDetailsViewModel
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            CategoryName = ticket.Category.Name,
            CategoryIsActive = ticket.Category.IsActive,
            Priority = ticket.Priority,
            Status = ticket.Status,
            CreatedByName = ticket.CreatedBy.DisplayName,
            AssignedToName = ticket.AssignedTo?.DisplayName,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            ResolvedAt = ticket.ResolvedAt,
            Resolution = ticket.Resolution,
            RowVersionBase64 = Convert.ToBase64String(ticket.RowVersion ?? []),
            Comments = ticket.Comments.Select(c => new CommentItemViewModel
            {
                Id = c.Id,
                AuthorName = c.Author.DisplayName,
                Body = c.Body,
                CreatedAt = c.CreatedAt
            }).ToList(),
            CanClaim = isAgent && ticket.Status == TicketStatus.New && ticket.AssignedToId is null,
            CanResolve = isAgent && ticket.Status == TicketStatus.InProgress && ticket.AssignedToId == userId,
            CanComment = ticket.Status != TicketStatus.Resolved && (isAgent || ticket.CreatedById == userId),
            CommentDraft = commentDraft,
            ResolutionDraft = resolutionDraft
        };
    }

    private async Task<IReadOnlyList<SelectListItem>> GetActiveCategoryOptionsAsync(
        int? selectedId,
        CancellationToken cancellationToken)
    {
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = selectedId.HasValue && c.Id == selectedId.Value
            })
            .ToListAsync(cancellationToken);
    }

    private static byte[] DecodeRowVersion(string? rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            return [];
        }

        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            return [];
        }
    }
}
