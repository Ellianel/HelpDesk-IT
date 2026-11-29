namespace HelpDesk.Web.Security;

public static class AppRoles
{
    public const string Requester = "Zgłaszający";
    public const string Agent = "Pracownik helpdesku";
    public const string Admin = "Administrator";

    public static readonly string[] All = [Requester, Agent, Admin];
}
