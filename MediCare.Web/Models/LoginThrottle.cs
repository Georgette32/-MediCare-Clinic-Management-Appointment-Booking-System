using Microsoft.Extensions.Caching.Memory;

namespace MediCare.Web.Models;

/// <summary>
/// Slows down wrong-password guessing without letting a stranger lock the real owner out. Failures are counted per
/// account AND per client address, so someone guessing from one place is slowed down, while the owner signing in from
/// their own address is not blocked by guesses made elsewhere. Identity's own lockout stays only as a high backstop
/// against guessing from many addresses.
/// </summary>
public static class LoginThrottle
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    /// <summary>True when this account has already failed too often from this client address inside the window.</summary>
    public static bool IsBlocked(IMemoryCache cache, string userName, string clientIp) =>
        cache.TryGetValue(Key(userName, clientIp), out FailureCounter? counter)
        && counter is not null
        && Volatile.Read(ref counter.Value) >= MaxFailures;

    /// <summary>Counts one wrong attempt. The window starts at the first failure and is not extended by later ones.</summary>
    public static void RecordFailure(IMemoryCache cache, string userName, string clientIp)
    {
        var counter = cache.GetOrCreate(Key(userName, clientIp), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Window;
            return new FailureCounter();
        });
        Interlocked.Increment(ref counter!.Value);
    }

    /// <summary>Forgets the failures after a successful sign-in.</summary>
    public static void Clear(IMemoryCache cache, string userName, string clientIp) =>
        cache.Remove(Key(userName, clientIp));

    private static string Key(string userName, string clientIp) =>
        "login-fail:" + userName.Trim().ToUpperInvariant() + "|" + clientIp;

    private sealed class FailureCounter
    {
        public int Value;
    }
}
