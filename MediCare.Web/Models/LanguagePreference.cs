namespace MediCare.Web.Models;

/// <summary>
/// The viewer's language: English or Arabic. Stored in a cookie and read on every request by the culture provider,
/// so the server renders the page in the right language (and direction) from the first byte.
/// </summary>
public static class LanguagePreference
{
    public const string CookieName = "mc-lang";
    public const string English = "en";
    public const string Arabic = "ar";

    /// <summary>Returns a known language for any input; anything unrecognised falls back to English.</summary>
    public static string Normalize(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        Arabic => Arabic,
        _ => English
    };

    public static bool IsRtl(string language) => Normalize(language) == Arabic;

    /// <summary>The language saved in this request's cookie, normalised (English when there is none).</summary>
    public static string Current(HttpContext context) =>
        Normalize(context.Request.Cookies[CookieName]);
}
