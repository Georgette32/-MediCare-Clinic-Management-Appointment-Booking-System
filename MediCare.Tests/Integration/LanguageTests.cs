using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace MediCare.Tests.Integration;

/// <summary>The Arabic / English switch: the saved choice, where it returns to, and what a bad value does.</summary>
[Collection(PageWorldCollection.Name)]
public sealed class LanguageTests(PageWorldFixture world)
{
    private static Task<HttpResponseMessage> SetLanguageAsync(PageSession session, string language, string returnUrl) =>
        session.PostFormAsync("/Language/Set", "/Account/Login", [new("language", language), new("returnUrl", returnUrl)]);

    private static string SetCookie(HttpResponseMessage response) =>
        string.Join("; ", response.Headers.TryGetValues("Set-Cookie", out var values) ? values : []);

    [Fact]
    public async Task Setting_arabic_stores_the_cookie_and_returns_to_the_local_page()
    {
        var session = PageSession.Anonymous(world.Factory);

        var response = await SetLanguageAsync(session, "ar", "/Account/Login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", PageSession.LocationPath(response));
        Assert.Contains("mc-lang=ar", SetCookie(response), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://evil.example/x")]
    [InlineData("//evil.example/x")]
    public async Task An_external_return_url_is_ignored(string returnUrl)
    {
        var session = PageSession.Anonymous(world.Factory);

        var response = await SetLanguageAsync(session, "ar", returnUrl);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", PageSession.LocationPath(response));
    }

    [Fact]
    public async Task An_unknown_language_is_stored_as_english()
    {
        var session = PageSession.Anonymous(world.Factory);

        var response = await SetLanguageAsync(session, "fr", "/Account/Login");

        Assert.Contains("mc-lang=en", SetCookie(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_fetch_header_gets_204_and_no_redirect()
    {
        var session = PageSession.Anonymous(world.Factory);
        var token = await session.AntiForgeryTokenFromAsync("/Account/Login");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Language/Set")
        {
            Content = new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("language", "ar"),
                new KeyValuePair<string, string>("returnUrl", "/Account/Login")
            ])
        };
        request.Headers.Add("X-Requested-With", "fetch");

        var response = await session.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Contains("mc-lang=ar", SetCookie(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_bad_cookie_value_still_renders_the_page_in_english()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetLanguageAsync(session, "ar", "/Account/Login");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/Account/Login");
        request.Headers.Add("Cookie", "mc-lang=fr");
        var response = await session.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("lang=\"en\"", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Default_pages_render_ltr_english()
    {
        var html = await PageSession.Anonymous(world.Factory).GetOkHtmlAsync("/Account/Login");

        Assert.Contains("<html lang=\"en\"", html, StringComparison.Ordinal);
        Assert.Contains("dir=\"ltr\"", html, StringComparison.Ordinal);
        Assert.Contains("bootstrap.min.css", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Arabic_pages_render_rtl_arabic()
    {
        var session = PageSession.Anonymous(world.Factory);
        await SetLanguageAsync(session, "ar", "/Account/Login");

        var html = await session.GetOkHtmlAsync("/Account/Login");

        Assert.Contains("lang=\"ar\"", html, StringComparison.Ordinal);
        Assert.Contains("dir=\"rtl\"", html, StringComparison.Ordinal);
        Assert.Contains("bootstrap.rtl.min.css", html, StringComparison.Ordinal);
        Assert.DoesNotContain("bootstrap.min.css", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Both_headers_carry_the_language_switch()
    {
        var publicHtml = await PageSession.Anonymous(world.Factory).GetOkHtmlAsync("/Account/Login");
        Assert.Equal(1, Count(publicHtml, "class=\"mc-lang\""));
        Assert.Equal(1, Count(publicHtml, "class=\"mc-theme\""));

        var doctor = await world.Data.CreateDoctorAsync();
        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        var appHtml = await session.GetOkHtmlAsync("/Doctor/Queue");
        Assert.Equal(1, Count(appHtml, "class=\"mc-lang\""));
        Assert.Equal(1, Count(appHtml, "class=\"mc-theme\""));
    }

    [Fact]
    public async Task The_layout_nav_is_translated()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        await session.PostFormAsync("/Language/Set", "/Doctor/Queue", [new("language", "ar"), new("returnUrl", "/Doctor/Queue")]);

        var html = await session.GetOkHtmlAsync("/Doctor/Queue");

        Assert.Contains("lang=\"ar\"", html, StringComparison.Ordinal);
        Assert.Contains("دور مرضاي", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<span>My queue</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<span>My statistics</span>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_patient_held_on_the_verify_page_can_still_switch_language()
    {
        var (phone, _) = PageTestData.NewEgyptianPhone();
        const string password = "PageTests-Signup-Pa55word!";
        var session = PageSession.Anonymous(world.Factory);
        var registered = await session.PostFormAsync("/Account/Register", "/Account/Register",
        [
            new("FullName", "Lina Language"), new("PhoneNumber", phone), new("Email", $"lang-{Guid.NewGuid():N}@example.invalid"),
            new("Password", password), new("ConfirmPassword", password)
        ]);
        Assert.Equal("/Account/VerifyEmail", PageSession.LocationPath(registered));

        var response = await session.PostFormAsync("/Language/Set", "/Account/VerifyEmail",
            [new("language", "ar"), new("returnUrl", "/Account/VerifyEmail")]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/VerifyEmail", PageSession.LocationPath(response));
        Assert.Contains("mc-lang=ar", SetCookie(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_user_held_on_the_change_password_page_can_still_switch_language()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        using (var scope = world.Factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<MediCare.Infrastructure.Identity.ApplicationUser>>();
            var user = await users.FindByIdAsync(doctor.UserId.ToString());
            user!.MustChangePassword = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }
        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        Assert.Equal("/Account/ChangePassword", PageSession.LocationPath(await session.GetAsync("/")));

        var response = await session.PostFormAsync("/Language/Set", "/Account/ChangePassword",
            [new("language", "ar"), new("returnUrl", "/Account/ChangePassword")]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/ChangePassword", PageSession.LocationPath(response));
        Assert.Contains("mc-lang=ar", SetCookie(response), StringComparison.Ordinal);
    }

    private static int Count(string text, string needle) =>
        (text.Length - text.Replace(needle, string.Empty, StringComparison.Ordinal).Length) / needle.Length;
}
