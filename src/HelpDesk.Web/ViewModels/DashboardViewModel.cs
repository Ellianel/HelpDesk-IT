namespace HelpDesk.Web.ViewModels;

public class DashboardViewModel
{
    public string DisplayName { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
    public bool IsAllOrganizationScope { get; set; }
    public int NewCount { get; set; }
    public int InProgressCount { get; set; }
    public int ResolvedCount { get; set; }
}
