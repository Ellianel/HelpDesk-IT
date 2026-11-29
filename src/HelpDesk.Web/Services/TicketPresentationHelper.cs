using HelpDesk.Web.Models;

namespace HelpDesk.Web.Services;

public static class TicketPresentationHelper
{
    public static string StatusLabel(TicketStatus status) => status switch
    {
        TicketStatus.New => "● Nowe",
        TicketStatus.InProgress => "◐ W realizacji",
        TicketStatus.Resolved => "✓ Rozwiązane",
        _ => status.ToString()
    };

    public static string StatusCssClass(TicketStatus status) => status switch
    {
        TicketStatus.New => "badge badge-new",
        TicketStatus.InProgress => "badge badge-progress",
        TicketStatus.Resolved => "badge badge-resolved",
        _ => "badge"
    };

    public static string PriorityLabel(TicketPriority priority) => priority switch
    {
        TicketPriority.High => "▲ Wysoki",
        TicketPriority.Medium => "■ Średni",
        TicketPriority.Low => "▼ Niski",
        _ => priority.ToString()
    };

    public static string PriorityCssClass(TicketPriority priority) => priority switch
    {
        TicketPriority.High => "badge badge-high",
        TicketPriority.Medium => "badge badge-medium",
        TicketPriority.Low => "badge badge-low",
        _ => "badge"
    };
}
