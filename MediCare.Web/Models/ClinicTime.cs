namespace MediCare.Web.Models;

/// <summary>Formats stored UTC instants in the clinic's configured time zone for display, in the request's culture.</summary>
public static class ClinicTime
{
    public static string Format(DateTimeOffset utc, TimeZoneInfo clinicZone, string format = "yyyy-MM-dd h:mm tt") =>
        TimeZoneInfo.ConvertTime(utc, clinicZone).ToString(format, Clock.Culture);

    public static string Format(DateTimeOffset? utc, TimeZoneInfo clinicZone, string format = "yyyy-MM-dd h:mm tt") =>
        utc is null ? "-" : Format(utc.Value, clinicZone, format);
}
