using MediCare.Infrastructure.Identity;
using MediCare.Web.Controllers;
using MediCare.Web.Filters;
using Microsoft.Extensions.Configuration;

namespace MediCare.Tests;

public sealed class AccountSecurityTests
{
    [Fact]
    public void Bootstrap_admin_configuration_is_required_and_has_no_credential_defaults()
    {
        var configuration = new ConfigurationBuilder().Build();
        var exception = Assert.Throws<InvalidOperationException>(() => InitialAdminSettings.FromConfiguration(configuration));
        Assert.Contains("BootstrapAdmin:Email", exception.Message);
    }

    [Fact]
    public void Bootstrap_admin_keys_can_be_left_out_entirely_but_not_half_set()
    {
        Assert.Null(InitialAdminSettings.FromConfigurationIfPresent(new ConfigurationBuilder().Build()));

        var partial = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["BootstrapAdmin:Email"] = "admin@example.invalid" })
            .Build();
        var exception = Assert.Throws<InvalidOperationException>(() => InitialAdminSettings.FromConfigurationIfPresent(partial));
        Assert.Contains("BootstrapAdmin:Password", exception.Message);
    }

    [Theory]
    [InlineData("/Home/Index", true, true)]
    [InlineData("/Account/Login", true, true)]
    [InlineData("/Account/ChangePassword", true, false)]
    [InlineData("/Account/Logout", true, false)]
    [InlineData("/css/site.css", true, false)]
    [InlineData("/Reports/export.csv", true, true)]
    [InlineData("/Home/Index", false, false)]
    [InlineData("/MediCare.Web.styles.css", true, false)]
    [InlineData("/Reception/Patients/x.styles.css", true, true)]
    [InlineData("/Account/Profile/x.styles.css", true, true)]
    public void Password_gate_redirects_until_change_except_password_change_logout_and_static_files(string path, bool mustChange, bool expected)
    {
        Assert.Equal(expected, MustChangePasswordPolicy.ShouldRedirect(mustChange, new Microsoft.AspNetCore.Http.PathString(path)));
    }

    [Theory]
    [InlineData("/MediCare.Web.styles.css", true)]
    [InlineData("/css/site.css", true)]
    [InlineData("/Reception/Patients/x.styles.css", false)]
    [InlineData("/Reception/ResetPatientPassword/x.styles.css", false)]
    [InlineData("/Admin/x.styles.css", false)]
    public void Only_real_static_paths_skip_the_session_guard(string path, bool expected)
    {
        Assert.Equal(expected, MustChangePasswordPolicy.IsStaticAsset(new Microsoft.AspNetCore.Http.PathString(path)));
    }

    [Fact]
    public void Password_change_post_requires_antiforgery()
    {
        var method = typeof(AccountController).GetMethod(nameof(AccountController.ChangePassword), [typeof(MediCare.Web.Models.ChangePasswordViewModel)]);
        Assert.NotNull(method);
        Assert.NotNull(method!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.ValidateAntiForgeryTokenAttribute), false).SingleOrDefault());
    }
}
