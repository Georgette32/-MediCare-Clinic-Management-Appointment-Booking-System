using System.Globalization;
using System.Reflection;
using Xunit.Sdk;

namespace MediCare.Tests;

/// <summary>
/// Pins the thread's culture to en-US for tests that call display helpers directly. Those helpers follow
/// <c>CultureInfo.CurrentCulture</c> (the request culture in the app), so without this an English assertion such as
/// "2:30 PM" would depend on the machine's regional settings. The culture is set before the test body runs, flows with the
/// async execution context, and is put back afterwards.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class UseEnglishCultureAttribute : BeforeAfterTestAttribute
{
    private CultureInfo? _culture;
    private CultureInfo? _uiCulture;

    public override void Before(MethodInfo methodUnderTest)
    {
        _culture = CultureInfo.CurrentCulture;
        _uiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }

    public override void After(MethodInfo methodUnderTest)
    {
        CultureInfo.CurrentCulture = _culture ?? CultureInfo.CurrentCulture;
        CultureInfo.CurrentUICulture = _uiCulture ?? CultureInfo.CurrentUICulture;
    }
}
