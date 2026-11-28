using System.Net;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests.Integration;

/// <summary>
/// The default route takes any last segment as an id, so "/Controller/Action/x.styles.css" reaches a real action. The
/// session guard must still run for it.
/// </summary>
[Collection(PageWorldCollection.Name)]
public sealed class SessionGuardBypassTests(PageWorldFixture world)
{
    [Fact]
    public async Task Deactivated_staff_session_is_ended_even_with_a_static_looking_suffix()
    {
        var receptionist = await world.Data.CreateReceptionistAsync();
        var session = await PageSession.SignInAsync(world.Factory, receptionist.UserName, receptionist.Password);
        await session.GetOkHtmlAsync("/Reception/Patients");
        var stampBefore = await StampOfAsync(receptionist.UserId);

        var admin = await PageSession.SignInAsync(world.Factory, world.Admin.UserName, world.Admin.Password);
        var deactivate = await admin.PostFormAsync(
            "/Admin/SetStaffActive",
            "/Admin/Staff",
            [new("userId", receptionist.UserId.ToString()), new("isActive", "false")]);
        Assert.Equal(HttpStatusCode.Redirect, deactivate.StatusCode);
        Assert.NotEqual(stampBefore, await StampOfAsync(receptionist.UserId));

        var bypass = await session.GetAsync("/Reception/Patients/x.styles.css");
        Assert.Equal(HttpStatusCode.Redirect, bypass.StatusCode);
        Assert.StartsWith("/Account/Login", PageSession.LocationPath(bypass), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unverified_patient_cannot_skip_email_verification_with_a_static_looking_suffix()
    {
        var (local, _) = PageTestData.NewEgyptianPhone();
        var register = await PageSession.Anonymous(world.Factory).PostFormAsync(
            "/Account/Register",
            "/Account/Register",
            [
                new("PhoneNumber", local),
                new("FullName", "Suffix Bypass Attempt"),
                new("Email", $"suffix-{Guid.NewGuid():N}@example.invalid"),
                new("Password", PageTestData.UserPassword),
                new("ConfirmPassword", PageTestData.UserPassword)
            ]);
        Assert.Equal(HttpStatusCode.Redirect, register.StatusCode);

        var session = await PageSession.SignInAsync(world.Factory, local, PageTestData.UserPassword);
        var bypass = await session.GetAsync("/Appointments/Mine/x.styles.css");
        Assert.Equal(HttpStatusCode.Redirect, bypass.StatusCode);
        Assert.Equal("/Account/VerifyEmail", PageSession.LocationPath(bypass));
    }

    private Task<string?> StampOfAsync(Guid userId) =>
        world.Data.QueryAsync(context =>
            context.Users.Where(user => user.Id == userId).Select(user => user.SecurityStamp).SingleAsync());
}
