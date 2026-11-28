using EbaySellerTool.Api.Settings;
using EbaySellerTool.Core.Ebay.Auth;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Api;

public class PendingSignInTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));
    private readonly PendingSignIn _pending;
    private readonly SignInAttempt _attempt;

    public PendingSignInTests()
    {
        _pending = new PendingSignIn(_timeProvider);
        _attempt = new SignInAttempt(new Uri("https://auth.test/consent"), "STATE", _timeProvider.GetUtcNow());
    }

    [Fact]
    public void Find_RecentAttempt_ReturnsIt()
    {
        _pending.Set(_attempt);
        _timeProvider.Advance(TimeSpan.FromMinutes(14));

        Assert.Same(_attempt, _pending.Find());
    }

    [Fact]
    public void Find_AttemptOlderThan15Minutes_ReturnsNull()
    {
        _pending.Set(_attempt);
        _timeProvider.Advance(TimeSpan.FromMinutes(15));

        Assert.Null(_pending.Find());
    }

    [Fact]
    public void Clear_RemovesAttempt()
    {
        _pending.Set(_attempt);

        _pending.Clear();

        Assert.Null(_pending.Find());
    }
}
