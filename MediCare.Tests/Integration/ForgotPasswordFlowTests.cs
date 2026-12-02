using System.Net;
using System.Text.RegularExpressions;

namespace MediCare.Tests.Integration;

/// <summary>"Forgot your password?" on the sign-in page, end to end: the emailed temporary password and its limits.</summary>
[Collection(PageWorldCollection.Name)]
public sealed partial class ForgotPasswordFlowTests(PageWorldFixture world)
{
    private const string FormPath = "/Account/ForgotPassword";

    [Fact]
    public async Task The_sign_in_page_links_to_the_forgot_password_page()
    {
        var html = await PageSession.Anonymous(world.Factory).GetOkHtmlAsync("/Account/Login");

        Assert.Contains("href=\"/Account/ForgotPassword\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Asking_for_a_temporary_password_emails_it_replaces_the_old_one_and_forces_a_change()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(FormPath, PageSession.LocationPath(response));
        var confirmation = await session.GetOkHtmlAsync(FormPath);
        Assert.Contains("we have sent a temporary password", confirmation, StringComparison.Ordinal);

        var message = Assert.Single(EmailsTo(doctor.UserName));
        Assert.True(message.Sensitive);
        Assert.Contains("you asked to reset your MediCare password", message.HtmlBody, StringComparison.Ordinal);
        var temporaryPassword = TemporaryPasswordRegex().Match(message.TextBody).Groups[1].Value;
        Assert.NotEmpty(temporaryPassword);

        // The old password stops working; the emailed one signs in but only leads to the change-password page.
        await Assert.ThrowsAsync<InvalidOperationException>(() => PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password));
        var signedIn = await PageSession.SignInAsync(world.Factory, doctor.UserName, temporaryPassword);
        var forced = await signedIn.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, forced.StatusCode);
        Assert.Equal("/Account/ChangePassword", PageSession.LocationPath(forced));
    }

    [Fact]
    public async Task A_second_request_inside_the_cooldown_sends_nothing_and_changes_nothing()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = PageSession.Anonymous(world.Factory);

        await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        var firstPassword = TemporaryPasswordRegex().Match(Assert.Single(EmailsTo(doctor.UserName)).TextBody).Groups[1].Value;

        var again = await session.PostFormAsync(FormPath, FormPath, [new("UserName", doctor.UserName)]);
        Assert.Equal(HttpStatusCode.Redirect, again.StatusCode);
        Assert.Single(EmailsTo(doctor.UserName));
        // The first temporary password is still the current one.
        Assert.NotNull(await PageSession.SignInAsync(world.Factory, doctor.UserName, firstPassword));
    }

    [Fact]
    public async Task An_unknown_account_gets_the_same_answer_and_no_email()
    {
        var unknown = $"nobody-{Guid.NewGuid():N}@example.invalid";
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", unknown)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(FormPath, PageSession.LocationPath(response));
        Assert.Contains("we have sent a temporary password", await session.GetOkHtmlAsync(FormPath), StringComparison.Ordinal);
        Assert.Empty(EmailsTo(unknown));
    }

    [Fact]
    public async Task A_patient_with_no_confirmed_email_is_not_reset()
    {
        var patient = await world.Data.CreatePatientAsync();
        var session = PageSession.Anonymous(world.Factory);

        var response = await session.PostFormAsync(FormPath, FormPath, [new("UserName", patient.PhoneNumber)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        // Nothing could be delivered, so the password must still be the one the patient knows.
        Assert.NotNull(await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, patient.Password));
    }

    [Fact]
    public async Task An_admin_account_cannot_be_reset_from_the_sign_in_page()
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

    [GeneratedRegex(@"temporary password is:\s+(\S+)")]
    private static partial Regex TemporaryPasswordRegex();
}
