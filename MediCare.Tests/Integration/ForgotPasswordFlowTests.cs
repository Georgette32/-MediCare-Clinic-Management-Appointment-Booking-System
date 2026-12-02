using System.Net;
using System.Text.RegularExpressions;

namespace MediCare.Tests.Integration;

/// <summary>"Forgot your password?" on the sign-in page, end to end: the emailed one-time reset link and its limits.</summary>
[Collection(PageWorldCollection.Name)]
public sealed partial class ForgotPasswordFlowTests(PageWorldFixture world)
{
    private const string FormPath = "/Account/ForgotPassword";
    private const string ResetPath = "/Account/ResetPassword";
    private const string NewPassword = "PageTests-Reset-Pa55word!";
    private const string SentMessage = "we have sent it a link to choose a new password";
    private const string ExpiredMessage = "This link has expired or was already used. Ask for a new one.";

    [Fact]
    public async Task The_sign_in_page_links_to_the_forgot_password_page()
    {
        var html = await PageSession.Anonymous(world.Factory).GetOkHtmlAsync("/Account/Login");

        Assert.Contains("href=\"/Account/ForgotPassword\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Asking_for_a_reset_link_emails_it_and_keeps_the_old_password_working()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(FormPath, PageSession.LocationPath(response));
        var confirmation = await session.GetOkHtmlAsync(FormPath);
        Assert.Contains(SentMessage, confirmation, StringComparison.Ordinal);

        var message = Assert.Single(EmailsTo(doctor.UserName));
        Assert.True(message.Sensitive);
        Assert.Contains(ResetLink(message), message.TextBody, StringComparison.Ordinal);

        // Nothing changes until the link is used, so the current password still signs in.
        Assert.NotNull(await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password));
    }

    [Fact]
    public async Task The_link_sets_a_new_password_once()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);
        await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        var link = ResetLink(Assert.Single(EmailsTo(doctor.UserName)));

        var page = await session.GetOkHtmlAsync(link);
        Assert.Contains("Choose a new password", page, StringComparison.Ordinal);

        var response = await session.PostFormAsync(ResetPath, link,
        [
            new("UserId", QueryValue(link, "userId")),
            new("Token", QueryValue(link, "token")),
            new("NewPassword", NewPassword),
            new("ConfirmPassword", NewPassword)
        ]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", PageSession.LocationPath(response));

        Assert.NotNull(await PageSession.SignInAsync(world.Factory, doctor.UserName, NewPassword));
        await Assert.ThrowsAsync<InvalidOperationException>(() => PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password));

        // The same link cannot be used twice.
        var again = await session.GetOkHtmlAsync(link);
        Assert.Contains(ExpiredMessage, again, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_tampered_link_is_refused_and_changes_nothing()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);
        await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        var userId = QueryValue(ResetLink(Assert.Single(EmailsTo(doctor.UserName))), "userId");

        var tampered = await session.GetOkHtmlAsync($"{ResetPath}?userId={userId}&token=bogus");
        Assert.Contains(ExpiredMessage, tampered, StringComparison.Ordinal);

        // A form posted with a bogus token is refused the same way; the antiforgery token comes from another page of the session.
        var post = await session.PostFormAsync(ResetPath, FormPath,
        [
            new("UserId", userId),
            new("Token", "bogus"),
            new("NewPassword", NewPassword),
            new("ConfirmPassword", NewPassword)
        ]);
        Assert.Equal(HttpStatusCode.OK, post.StatusCode);
        Assert.Contains(ExpiredMessage, await post.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        Assert.NotNull(await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password));
        await Assert.ThrowsAsync<InvalidOperationException>(() => PageSession.SignInAsync(world.Factory, doctor.UserName, NewPassword));
    }

    [Fact]
    public async Task A_second_request_inside_the_cooldown_sends_nothing_and_the_first_link_still_works()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);

        await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        var link = ResetLink(Assert.Single(EmailsTo(doctor.UserName)));

        var again = await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        Assert.Equal(HttpStatusCode.Redirect, again.StatusCode);
        Assert.Single(EmailsTo(doctor.UserName));
        Assert.Contains("Choose a new password", await session.GetOkHtmlAsync(link), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_account_gets_the_same_answer_and_no_email()
    {
        var unknown = $"nobody-{Guid.NewGuid():N}@example.invalid";
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", unknown)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(FormPath, PageSession.LocationPath(response));
        Assert.Contains(SentMessage, await session.GetOkHtmlAsync(FormPath), StringComparison.Ordinal);
        Assert.Empty(EmailsTo(unknown));
    }

    [Fact]
    public async Task A_patient_with_no_confirmed_email_is_not_sent_a_link()
    {
        var patient = await world.Data.CreatePatientAsync();
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", patient.PhoneNumber)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, patient.Password));
    }

    [Fact]
    public async Task An_admin_account_is_not_sent_a_link_from_the_sign_in_page()
    {
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", MediCareWebApplicationFactory.AdminEmail)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Empty(EmailsTo(MediCareWebApplicationFactory.AdminEmail));
        Assert.NotNull(await PageSession.SignInAsync(world.Factory, MediCareWebApplicationFactory.AdminEmail, MediCareWebApplicationFactory.AdminPassword));
    }

    [Fact]
    public async Task A_malformed_entry_is_sent_back_to_the_form_with_a_message()
    {
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", "name@")]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("after @", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    private List<MediCare.Infrastructure.Email.EmailMessage> EmailsTo(string address) =>
        world.Factory.Emails.Sent.Where(item => string.Equals(item.ToAddress, address, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The path and query of the reset link in the email, still URL-escaped as it was sent.</summary>
    private static string ResetLink(MediCare.Infrastructure.Email.EmailMessage message)
    {
        var match = ResetLinkRegex().Match(message.TextBody);
        Assert.True(match.Success, "The email has no reset link.");
        return match.Value;
    }

    /// <summary>Reads one query value from a link and unescapes it, so a token can be posted back as the raw value.</summary>
    private static string QueryValue(string link, string name)
    {
        var query = link[(link.IndexOf('?') + 1)..];
        var pair = query.Split('&').Select(part => part.Split('=', 2)).First(parts => parts[0] == name);
        return Uri.UnescapeDataString(pair[1]);
    }

    [GeneratedRegex(@"/Account/ResetPassword\?[^\s]+")]
    private static partial Regex ResetLinkRegex();
}
