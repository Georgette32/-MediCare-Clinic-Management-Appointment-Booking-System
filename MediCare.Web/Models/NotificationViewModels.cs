using Microsoft.Extensions.Localization;

namespace MediCare.Web.Models;





public sealed record NotificationListItem(


    Guid Id,


    string Title,


    string Message,


    DateTimeOffset CreatedAtUtc,


    bool IsUnread,


    string? Link);





/// <summary>The Notifications page: one stacked list of the latest items. TotalCount tells whether older ones exist.</summary>


public sealed record NotificationsPageModel(IReadOnlyList<NotificationListItem> Items, int TotalCount)


{


    public bool HasOlder => TotalCount > Items.Count;


}





/// <summary>The bell in the top bar: the unread count and the newest notifications for the popup.</summary>


public sealed record NotificationBellModel(int UnreadCount, IReadOnlyList<NotificationListItem> Items, int TotalCount);





/// <summary>
/// "Just now", "12 min ago", "Today 2:05 PM", "Yesterday 6:00 PM", "21 Nov 9:30 AM": how long ago, in clinic time.
/// The English form is the default; pass a localizer to get the same text in the current language.
/// </summary>
public static class NotificationTime
{
    public static string Describe(DateTimeOffset createdUtc, DateTimeOffset nowUtc, TimeZoneInfo clinicZone) =>
        Build(createdUtc, nowUtc, clinicZone, null);

    public static string Describe(DateTimeOffset createdUtc, DateTimeOffset nowUtc, TimeZoneInfo clinicZone, IStringLocalizer localizer) =>
        Build(createdUtc, nowUtc, clinicZone, localizer);

    private static string Build(DateTimeOffset createdUtc, DateTimeOffset nowUtc, TimeZoneInfo clinicZone, IStringLocalizer? localizer)
    {
        var age = nowUtc - createdUtc;
        if (age < TimeSpan.FromMinutes(1))
            return Text(localizer, "Just now");
        if (age < TimeSpan.FromHours(1))
            return Text(localizer, "{0} min ago", (int)age.TotalMinutes);

        var created = TimeZoneInfo.ConvertTime(createdUtc, clinicZone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, clinicZone).DateTime);
        var day = DateOnly.FromDateTime(created.DateTime);
        if (day == today)
            return Text(localizer, "Today {0}", created.ToString(Clock.Format, Clock.Culture));
        if (day == today.AddDays(-1))
            return Text(localizer, "Yesterday {0}", created.ToString(Clock.Format, Clock.Culture));
        return created.Year == TimeZoneInfo.ConvertTime(nowUtc, clinicZone).Year
            ? created.ToString("d MMM h:mm tt", Clock.Culture)
            : created.ToString("d MMM yyyy", Clock.Culture);
    }

    private static string Text(IStringLocalizer? localizer, string format, params object[] arguments) =>
        localizer is null ? string.Format(Clock.Culture, format, arguments) : localizer[format, arguments].Value;
}
