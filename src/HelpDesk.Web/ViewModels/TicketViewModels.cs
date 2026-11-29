using System.ComponentModel.DataAnnotations;
using HelpDesk.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Web.ViewModels;

public class TicketListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public bool CategoryIsActive { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string? AssignedToName { get; set; }
}

public class TicketListViewModel
{
    public IReadOnlyList<TicketListItemViewModel> Items { get; set; } = [];
    public string? SearchQuery { get; set; }
    public TicketStatus? StatusFilter { get; set; }
    public TicketPriority? PriorityFilter { get; set; }
    public int? CategoryFilter { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public int PageSize { get; set; } = 20;
    public bool IsAllOrganizationScope { get; set; }
    public bool CanCreateTicket { get; set; }
    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchQuery)
        || StatusFilter.HasValue
        || PriorityFilter.HasValue
        || CategoryFilter.HasValue;

    public IReadOnlyList<SelectListItem> CategoryOptions { get; set; } = [];
}

public class CreateTicketViewModel
{
    [Required(ErrorMessage = "Tytuł zgłoszenia jest wymagany.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Tytuł zgłoszenia musi mieć od 5 do 150 znaków.")]
    [Display(Name = "Tytuł zgłoszenia")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis problemu jest wymagany.")]
    [StringLength(5000, MinimumLength = 10, ErrorMessage = "Opis problemu musi mieć od 10 do 5000 znaków.")]
    [Display(Name = "Opis problemu")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wybierz aktywną kategorię zgłoszenia.")]
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz aktywną kategorię zgłoszenia.")]
    [Display(Name = "Kategoria")]
    public int? CategoryId { get; set; }

    [Display(Name = "Priorytet")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public IReadOnlyList<SelectListItem> ActiveCategories { get; set; } = [];
}

public class CommentItemViewModel
{
    public int Id { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class TicketDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public bool CategoryIsActive { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string? AssignedToName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? Resolution { get; set; }
    public string RowVersionBase64 { get; set; } = string.Empty;
    public IReadOnlyList<CommentItemViewModel> Comments { get; set; } = [];
    public bool CanClaim { get; set; }
    public bool CanResolve { get; set; }
    public bool CanComment { get; set; }
    public string? CommentDraft { get; set; }
    public string? ResolutionDraft { get; set; }
}
