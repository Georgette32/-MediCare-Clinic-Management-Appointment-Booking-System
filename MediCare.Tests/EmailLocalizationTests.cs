using System.Globalization;
using System.Text.RegularExpressions;
using MediCare.Infrastructure.Email;

namespace MediCare.Tests;

/// <summary>The two account emails follow the request's UI language: Arabic reads right to left, English is unchanged, and codes and passwords stay Latin.</summary>
public sealed partial class EmailLocalizationTests
{
    private static readonly DateTimeOffset Expires = new(2026, 11, 26, 14, 32, 0, TimeSpan.FromHours(2));
    private const string Site = "https://medicare58.runasp.net/";

    private static T UnderCulture<T>(string culture, Func<T> action)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try { return action(); }
        finally { CultureInfo.CurrentUICulture = before; }
    }

    private static bool HasArabic(string text) => ArabicLetters().IsMatch(text);

    [GeneratedRegex(@"[؀-ۿ]")]
    private static partial Regex ArabicLetters();

    [Fact]
    public void Arabic_verification_email_is_right_to_left_and_keeps_the_code_latin()
    {
        var message = UnderCulture("ar", () => VerificationEmail.Build("Nour Mohamed", "482913", Expires, "nour@example.com", Site));

        Assert.True(HasArabic(message.Subject));
        Assert.Contains("482 913", message.Subject, StringComparison.Ordinal);
        Assert.True(HasArabic(message.TextBody));
        Assert.Contains("482 913", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("Nour", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("lang=\"ar\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("lang=\"en\"", message.HtmlBody, StringComparison.Ordinal);
        foreach (var digit in "482913")
            Assert.Contains($">{digit}</td>", message.HtmlBody, StringComparison.Ordinal);
        // The six boxes sit in a left-to-right table so the code does not read backwards.
        Assert.Contains("dir=\"ltr\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Your MediCare verification code", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Keep this code to yourself", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("cid:" + VerificationEmail.MarkContentId, message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("2:32", message.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("PM", message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Arabic_verification_email_still_encodes_the_name()
    {
        var message = UnderCulture("ar", () => VerificationEmail.Build("<b>Eve</b>", "123456", Expires, "eve@example.com", Site));

        Assert.DoesNotContain("<b>Eve</b>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;b&gt;Eve&lt;/b&gt;", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void English_verification_email_is_unchanged()
    {
        var message = UnderCulture("en-US", () => VerificationEmail.Build("Nour Mohamed", "482913", Expires, "nour@example.com", Site));

        Assert.Equal("482 913 is your MediCare verification code", message.Subject);
        Assert.Contains("Hi Nour,", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en\">", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.False(HasArabic(message.HtmlBody));
        Assert.False(HasArabic(message.TextBody));
    }

    [Fact]
    public void Arabic_temporary_password_email_is_right_to_left_and_keeps_the_password_verbatim()
    {
        const string Password = "Ab3$-temp<pass>";
        var message = UnderCulture("ar", () => TemporaryPasswordEmail.Build("Nour Mohamed", Password, "nour@example.com", Site));

        Assert.True(message.Sensitive);
        Assert.True(HasArabic(message.Subject));
        Assert.True(HasArabic(message.TextBody));
        Assert.Contains("\n" + Password + "\n", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("https://medicare58.runasp.net/Account/Login", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("lang=\"ar\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("dir=\"ltr\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("Ab3$-temp&lt;pass&gt;", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Your temporary password", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Sign in to MediCare", message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public void English_temporary_password_email_is_unchanged()
    {
        var message = UnderCulture("en-US", () => TemporaryPasswordEmail.Build("Nour Mohamed", "Ab3$-temp<pass>", "nour@example.com", Site));

        Assert.Equal("Your MediCare temporary password", message.Subject);
        Assert.Contains("The clinic reception reset your MediCare password. Your temporary password is:", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en\">", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.False(HasArabic(message.HtmlBody));
        Assert.False(HasArabic(message.TextBody));
    }

    private const string ResetUrl = "https://clinic.example/Account/ResetPassword?userId=1&token=a%2Bb";

    [Fact]
    public void English_password_reset_link_email_has_the_link_in_text_and_encoded_in_html()
    {
        var message = UnderCulture("en-US", () => PasswordResetLinkEmail.Build("Nour Mohamed", ResetUrl, "nour@example.com"));

        Assert.Equal("Choose a new MediCare password", message.Subject);
        Assert.True(message.Sensitive);
        Assert.Contains("\n" + ResetUrl + "\n", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("Your current password keeps working until you use it.", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("href=\"https://clinic.example/Account/ResetPassword?userId=1&amp;token=a%2Bb\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.False(HasArabic(message.HtmlBody));
    }

    [Fact]
    public void Arabic_password_reset_link_email_is_right_to_left_and_keeps_the_link_verbatim()
    {
        var message = UnderCulture("ar", () => PasswordResetLinkEmail.Build("Nour Mohamed", ResetUrl, "nour@example.com"));

        Assert.Equal("اختر كلمة مرور جديدة لـ MediCare", message.Subject);
        Assert.True(message.Sensitive);
        Assert.True(HasArabic(message.TextBody));
        Assert.Contains("\n" + ResetUrl + "\n", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("dir=\"rtl\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("lang=\"ar\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("dir=\"ltr\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&amp;token=a%2Bb", message.HtmlBody, StringComparison.Ordinal);
    }
}
