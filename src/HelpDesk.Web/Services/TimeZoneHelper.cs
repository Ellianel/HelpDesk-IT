using System.Globalization;

namespace HelpDesk.Web.Services;

public static class TimeZoneHelper
{
    private static readonly TimeZoneInfo WarsawZone = ResolveWarsawTimeZone();
    private static readonly CultureInfo PolishCulture = CultureInfo.GetCultureInfo("pl-PL");

    public static string FormatWarsaw(DateTimeOffset utcValue)
    {
        var local = TimeZoneInfo.ConvertTime(utcValue, WarsawZone);
        return local.ToString("dd.MM.yyyy HH:mm", PolishCulture);
    }

    public static string FormatWarsaw(DateTimeOffset? utcValue) =>
        utcValue.HasValue ? FormatWarsaw(utcValue.Value) : "—";

    private static TimeZoneInfo ResolveWarsawTimeZone()
    {
        foreach (var id in new[] { "Europe/Warsaw", "Central European Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }
}
