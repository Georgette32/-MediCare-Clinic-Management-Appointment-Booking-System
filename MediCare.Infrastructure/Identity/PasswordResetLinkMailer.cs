using MediCare.Infrastructure.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace MediCare.Infrastructure.Identity;

public interface IPasswordResetLinkMailer
{
    /// <summary>Emails a one-time "choose a new password" link to the account's confirmed address. Never throws for a mail failure.</summary>
    Task<TemporaryPasswordMail> SendAsync(Guid userId, string siteUrl, CancellationToken cancellationToken);
}

public sealed class PasswordResetLinkMailer(
    UserManager<ApplicationUser> users,
    IEmailSender sender,
    ILogger<PasswordResetLinkMailer> logger) : IPasswordResetLinkMailer
{
    public async Task<TemporaryPasswordMail> SendAsync(Guid userId, string siteUrl, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
            return new TemporaryPasswordMail(TemporaryPasswordMailStatus.NoEmail);
        // Only an address proven by a code: a pending sign-up or an address changed on the profile may be mistyped or
        // belong to someone else.
        if (!user.EmailConfirmed)
            return new TemporaryPasswordMail(TemporaryPasswordMailStatus.Unverified);

        try
        {
            // Nothing changes until the link is used, so the current password keeps working in the meantime.
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var url = siteUrl.TrimEnd('/') + "/Account/ResetPassword?userId=" + user.Id + "&token=" + Uri.EscapeDataString(token);
            await sender.SendAsync(PasswordResetLinkEmail.Build(user.FullName, url, user.Email), cancellationToken);
            return new TemporaryPasswordMail(TemporaryPasswordMailStatus.Sent, EmailCodeRules.Mask(user.Email));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Emailing the password reset link for account {UserId} failed.", user.Id);
            return new TemporaryPasswordMail(TemporaryPasswordMailStatus.Failed);
        }
    }
}
