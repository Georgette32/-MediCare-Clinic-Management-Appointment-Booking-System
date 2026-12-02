using MediCare.Web.Models;
using Microsoft.Extensions.Caching.Memory;

namespace MediCare.Tests;

public sealed class LoginThrottleTests
{
    private const string Account = "+201012345678";
    private const string Address = "203.0.113.10";

    [Fact]
    public void Blocks_after_five_failures_from_the_same_address()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());

        for (var attempt = 0; attempt < LoginThrottle.MaxFailures; attempt++)
            LoginThrottle.RecordFailure(cache, Account, Address);

        Assert.True(LoginThrottle.IsBlocked(cache, Account, Address));
    }

    [Fact]
    public void Four_failures_do_not_block()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());

        for (var attempt = 0; attempt < LoginThrottle.MaxFailures - 1; attempt++)
            LoginThrottle.RecordFailure(cache, Account, Address);

        Assert.False(LoginThrottle.IsBlocked(cache, Account, Address));
    }

    [Fact]
    public void The_same_account_from_another_address_is_not_blocked()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        for (var attempt = 0; attempt < LoginThrottle.MaxFailures; attempt++)
            LoginThrottle.RecordFailure(cache, Account, Address);

        Assert.False(LoginThrottle.IsBlocked(cache, Account, "198.51.100.7"));
    }

    [Fact]
    public void A_different_account_from_the_same_address_is_not_blocked()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        for (var attempt = 0; attempt < LoginThrottle.MaxFailures; attempt++)
            LoginThrottle.RecordFailure(cache, Account, Address);

        Assert.False(LoginThrottle.IsBlocked(cache, "+201098765432", Address));
    }

    [Fact]
    public void Clear_unblocks_the_account_from_that_address()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        for (var attempt = 0; attempt < LoginThrottle.MaxFailures; attempt++)
            LoginThrottle.RecordFailure(cache, Account, Address);

        LoginThrottle.Clear(cache, Account, Address);

        Assert.False(LoginThrottle.IsBlocked(cache, Account, Address));
    }

    [Fact]
    public void Account_names_match_ignoring_case_and_surrounding_spaces()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        for (var attempt = 0; attempt < LoginThrottle.MaxFailures; attempt++)
            LoginThrottle.RecordFailure(cache, "  Nour.Mohamed@Example.com ", Address);

        Assert.True(LoginThrottle.IsBlocked(cache, "nour.mohamed@example.com", Address));
    }
}
