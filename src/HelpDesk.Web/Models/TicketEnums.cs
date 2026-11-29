using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Web.Models;

public enum TicketPriority
{
    [Display(Name = "Niski")]
    Low = 1,

    [Display(Name = "Średni")]
    Medium = 2,

    [Display(Name = "Wysoki")]
    High = 3
}

public enum TicketStatus
{
    [Display(Name = "Nowe")]
    New = 1,

    [Display(Name = "W realizacji")]
    InProgress = 2,

    [Display(Name = "Rozwiązane")]
    Resolved = 3
}
