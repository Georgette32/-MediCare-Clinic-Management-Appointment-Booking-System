using System.Globalization;

namespace MediCare.Web.Models;

/// <summary>The cultures the site renders in. Built once and shared by the request-localization setup and the tests.</summary>
public static class SupportedLanguages
{
    /// <summary>
    /// Egyptian Arabic for dates and month names, but with Latin digits and "." decimals (the invariant number format), so model
    /// binding and the client scripts that parse numbers keep working. A writable clone, because a cultureless number format
    /// cannot be assigned to a read-only culture.
    /// </summary>
    public static CultureInfo ArabicEgypt { get; } = CreateArabicEgypt();

    private static CultureInfo CreateArabicEgypt()
    {
        var culture = new CultureInfo("ar-EG", false);
        culture.NumberFormat = CultureInfo.InvariantCulture.NumberFormat;
        return culture;
    }
}
