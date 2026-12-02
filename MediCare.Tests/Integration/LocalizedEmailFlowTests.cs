using System.Net;
using System.Text.RegularExpressions;

namespace MediCare.Tests.Integration;

/// <summary>Mail is built on the request thread, so switching to Arabic first gives the user an Arabic temporary-password email.</summary>
[Collection(PageWorldCollection.Name)]
public sealed partial class LocalizedEmailFlowTests(PageWorldFixture world)
{
    private const string FormPath = "/Account/ForgotPassword";

    [Fact]
    public async Task Forgot_password_in_arabic_sends_an_arabic_email_with_a_latin_password()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);
        await session.PostFormAsync("/Language/Set", "/Account/Login", [new("language", "ar"), new("returnUrl", "/Account/Login")]);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var message = Assert.Single(world.Factory.Emails.Sent,
            item => string.Equals(item.ToAddress, doctor.UserName, StringComparison.OrdinalIgnoreCase));
        Assert.Equal("كلمة مرور MediCare المؤقتة", message.Subject);
        Assert.Contains("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);

        var temporaryPassword = ArabicTemporaryPasswordRegex().Match(message.TextBody).Groups[1].Value;
        Assert.NotEmpty(temporaryPassword);
        Assert.Matches(@"^[\x21-\x7E]+$", temporaryPassword);   // printable ASCII only: no Arabic-Indic digits or letters

        // The emailed password is a real one: it signs in and leads to the forced change-password page.
        var signedIn = await PageSession.SignInAsync(world.Factory, doctor.UserName, temporaryPassword);
        var forced = await signedIn.GetAsync("/");
        Assert.Equal("/Account/ChangePassword", PageSession.LocationPath(forced));
    }

    [GeneratedRegex(@"هي:\s+(\S+)")]
    private static partial Regex ArabicTemporaryPasswordRegex();
}
