using System.Net;
using System.Text.RegularExpressions;

namespace MediCare.Tests.Integration;

/// <summary>Mail is built on the request thread, so switching to Arabic first gives the user an Arabic reset-link email.</summary>
[Collection(PageWorldCollection.Name)]
public sealed partial class LocalizedEmailFlowTests(PageWorldFixture world)
{
    private const string FormPath = "/Account/ForgotPassword";

    [Fact]
    public async Task Forgot_password_in_arabic_sends_an_arabic_email_with_a_working_latin_link()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);
        await session.PostFormAsync("/Language/Set", "/Account/Login", [new("language", "ar"), new("returnUrl", "/Account/Login")]);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var message = Assert.Single(world.Factory.Emails.Sent,
            item => string.Equals(item.ToAddress, doctor.UserName, StringComparison.OrdinalIgnoreCase));
        Assert.Equal("اختر كلمة مرور جديدة لـ MediCare", message.Subject);
        Assert.Contains("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);

        var link = ResetLinkRegex().Match(message.TextBody).Value;
        Assert.NotEmpty(link);
        Assert.Matches(@"^[\x21-\x7E]+$", link);   // printable ASCII only: no Arabic-Indic digits or letters

        // The emailed link is a real one: it opens the form to choose a new password.
        var page = await session.GetOkHtmlAsync(link);
        Assert.Contains("name=\"NewPassword\"", page, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"/Account/ResetPassword\?\S+")]
    private static partial Regex ResetLinkRegex();
}
