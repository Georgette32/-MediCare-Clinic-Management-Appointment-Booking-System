using System.Globalization;

namespace MediCare.Web.Models;

/// <summary>
/// How clock times are shown to people: 12-hour with AM/PM ("2:30 PM"). The culture is the request's own: English by
/// default, or Arabic (Latin digits, Arabic AM/PM marker and day and month names) after the language switch.
/// Values that forms and links post back keep the 24-hour "HH:mm" form the server parses.
/// </summary>
public static class Clock
{
    public const string Format = "h:mm tt";
    public static CultureInfo Culture => CultureInfo.CurrentCulture;
}
