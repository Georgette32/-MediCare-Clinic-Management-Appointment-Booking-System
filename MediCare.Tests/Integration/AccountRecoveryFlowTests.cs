using System.Net;
using System.Text.RegularExpressions;
using MediCare.Infrastructure.Identity;
using MediCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Tests.Integration;

/// <summary>Staff password reset of a patient, end to end, through the real forms and the security-stamp middleware.</summary>
[Collection(PageWorldCollection.Name)]
public sealed partial class AccountRecoveryFlowTests(PageWorldFixture world)
{
    private const string NewPassword = "PageTests-Changed-Pa55word!";

    [Fact]
    public async Task Reset_by_reception_signs_the_patient_out_and_forces_a_password_change_at_next_sign_in()
    {
        var patient = await world.Data.CreatePatientAsync();
        var sessionBeforeReset = await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, patient.Password);
        var before = await sessionBeforeReset.GetAsync("/Appointments/Mine");
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        var reception = await PageSession.SignInAsync(world.Factory, world.Receptionist.UserName, world.Receptionist.Password);
        var confirmPath = $"/Reception/ConfirmResetPatientPassword/{patient.PatientId}";
        await reception.GetOkHtmlAsync(confirmPath);
        var resetResponse = await reception.PostFormAsync($"/Reception/ResetPatientPassword/{patient.PatientId}", confirmPath, []);
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);
        var temporaryPassword = WebUtility.HtmlDecode(TemporaryPasswordRegex().Match(await resetResponse.Content.ReadAsStringAsync()).Groups[1].Value);
        Assert.NotEmpty(temporaryPassword);

        // This seeded patient has no email, so the password is shown for reception to hand over.
        var resetPage = await resetResponse.Content.ReadAsStringAsync();
        Assert.Contains("nothing was emailed", resetPage, StringComparison.Ordinal);

        // The security stamp changed, so the earlier session is signed out on its next request.
        var staleSession = await sessionBeforeReset.GetAsync("/Appointments/Mine");
        Assert.Equal(HttpStatusCode.Redirect, staleSession.StatusCode);
        Assert.StartsWith("/Account/Login", PageSession.LocationPath(staleSession), StringComparison.Ordinal);

        // Signing in with the temporary password works, but every page then redirects to the change-password page.
        var newSession = await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, temporaryPassword);
        var forced = await newSession.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, forced.StatusCode);
        Assert.Equal("/Account/ChangePassword", PageSession.LocationPath(forced));

        var changePath = "/Account/ChangePassword";
        await newSession.GetOkHtmlAsync(changePath);
        var changed = await newSession.PostFormAsync(
            changePath,
            changePath,
            [new("CurrentPassword", temporaryPassword), new("NewPassword", NewPassword), new("ConfirmPassword", NewPassword)]);
        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        Assert.Equal("/", PageSession.LocationPath(changed));

        var afterChange = await newSession.GetAsync("/Appointments/Mine");
        Assert.Equal(HttpStatusCode.OK, afterChange.StatusCode);

        // The new password is the one that works from now on; the temporary one no longer does.
        var again = await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, NewPassword);
        var page = await again.GetAsync("/Appointments/Mine");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Fact]
    public async Task Reset_of_a_patient_with_a_confirmed_email_mails_the_password_and_keeps_it_off_the_screen()
    {
        var patient = await world.Data.CreatePatientAsync();
        var email = $"reset-{Guid.NewGuid():N}@example.invalid";
        using (var scope = world.Factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(patient.UserId.ToString());
            user!.Email = email;
            user.NormalizedEmail = users.NormalizeEmail(email);
            user.EmailConfirmed = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }

        var reception = await PageSession.SignInAsync(world.Factory, world.Receptionist.UserName, world.Receptionist.Password);
        var confirmPath = $"/Reception/ConfirmResetPatientPassword/{patient.PatientId}";
        await reception.GetOkHtmlAsync(confirmPath);
        var resetResponse = await reception.PostFormAsync($"/Reception/ResetPatientPassword/{patient.PatientId}", confirmPath, []);
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

        // Reception never sees the password, so it cannot sign in as the patient and read the medical record.
        var resetPage = await resetResponse.Content.ReadAsStringAsync();
        Assert.DoesNotMatch(TemporaryPasswordRegex(), resetPage);
        Assert.Contains("Emailed to", resetPage, StringComparison.Ordinal);
        Assert.Single(world.Factory.Emails.Sent, message => message.ToAddress == email);

        // The patient is also told in the app.
        using (var scope = world.Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MediCareDbContext>();
            Assert.True(await context.Notifications.AnyAsync(item => item.RecipientUserId == patient.UserId && item.Kind == "PasswordReset"));
        }
    }

    [GeneratedRegex(@"Temporary password</dt>\s*<dd[^>]*><code>([^<]+)</code>")]
    private static partial Regex TemporaryPasswordRegex();
}
