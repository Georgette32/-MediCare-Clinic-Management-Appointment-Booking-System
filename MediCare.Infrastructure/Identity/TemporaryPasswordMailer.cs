using MediCare.Infrastructure.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace MediCare.Infrastructure.Identity;

public enum TemporaryPasswordMailStatus { Sent, NoEmail, Unverified, Failed }

public sealed record TemporaryPasswordMail(TemporaryPasswordMailStatus Status, string? MaskedEmail = null);

public interface ITemporaryPasswordMailer
{
    /// <summary>Emails a freshly reset temporary password to the account's address. Never throws for a mail failure.</summary>
    Task<TemporaryPasswordMail> SendAsync(
        Guid userId, string temporaryPassword, string siteUrl, CancellationToken cancellationToken, bool requestedByUser = false);
}

public sealed class TemporaryPasswordMailer(
    UserManager<ApplicationUser> users,
    IEmailSender sender,
    ILogger<TemporaryPasswordMailer> logger) : ITemporaryPasswordMailer
{
    public async Task<TemporaryPasswordMail> SendAsync(
        Guid userId, string temporaryPassword, string siteUrl, CancellationToken cancellationToken, bool requestedByUser = false)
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
            await sender.SendAsync(TemporaryPasswordEmail.Build(user.FullName, temporaryPassword, user.Email, siteUrl, requestedByUser), cancellationToken);
            return new TemporaryPasswordMail(TemporaryPasswordMailStatus.Sent, EmailCodeRules.Mask(user.Email));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The reset already happened; the password is still on screen for reception to hand over.
            logger.LogError(exception, "Emailing the temporary password for account {UserId} failed.", user.Id);
            return new TemporaryPasswordMail(TemporaryPasswordMailStatus.Failed);
        }
    }
}
