using System.Reflection;

namespace HelpDesk.Web.Services;

public sealed class AppMetadata
{
    public string Version { get; }
    public string Commit { get; }

    public AppMetadata(IConfiguration configuration)
    {
        Version = configuration["APP_VERSION"]
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)
            ?? "0.2.0";

        Commit = configuration["APP_COMMIT"] ?? "dev";
    }
}
