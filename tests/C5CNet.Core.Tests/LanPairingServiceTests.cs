using C5CNet.Core.Server;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class LanPairingServiceTests
{
    [Fact]
    public void ValidPin_IssuesTokenAndValidates()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var service = new LanPairingService(time);

        Assert.Equal(6, service.CurrentPin.Length);
        Assert.All(service.CurrentPin, c => Assert.True(char.IsAsciiDigit(c)));

        var paired = service.TryPair(service.CurrentPin, "192.168.1.42", out var token);

        Assert.True(paired);
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(token!.Length >= 43); // 256-bit base64url
        Assert.True(service.ValidateToken(token));
        Assert.Equal(1, service.ActiveTokenCount);
        Assert.False(service.ValidateToken("invalid-token"));
        Assert.False(service.ValidateToken(null));
        Assert.False(service.ValidateToken("   "));

        var summary = service.ToString();
        Assert.DoesNotContain(service.CurrentPin, summary, StringComparison.Ordinal);
        Assert.DoesNotContain(token, summary, StringComparison.Ordinal);
    }

    [Fact]
    public void FiveWrongPins_TriggersCooldownLockout()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var service = new LanPairingService(time, lockoutDuration: TimeSpan.FromSeconds(30));
        var wrongPin = service.CurrentPin == "000000" ? "111111" : "000000";

        for (var i = 0; i < 4; i++)
        {
            var attempt = service.AttemptPair(wrongPin, "tablet-a");
            Assert.False(attempt.Succeeded);
            Assert.Equal(PairingOutcome.InvalidPin, attempt.Outcome);
            Assert.False(service.IsLockedOut("tablet-a"));
        }

        // 5th bad PIN triggers 30s lockout.
        var fifth = service.AttemptPair(wrongPin, "tablet-a");
        Assert.False(fifth.Succeeded);
        Assert.Equal(PairingOutcome.LockedOut, fifth.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(30), fifth.RetryAfter);
        Assert.True(service.IsLockedOut("tablet-a"));

        // Even the valid PIN is rejected while locked out.
        time.Advance(TimeSpan.FromSeconds(10));
        var blockedValid = service.AttemptPair(service.CurrentPin, "tablet-a");
        Assert.False(blockedValid.Succeeded);
        Assert.Equal(PairingOutcome.LockedOut, blockedValid.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(20), blockedValid.RetryAfter);
        Assert.False(service.TryPair(service.CurrentPin, "tablet-a", out var blockedToken));
        Assert.Null(blockedToken);

        // Another unaffected client can still pair with the valid PIN.
        Assert.True(service.TryPair(service.CurrentPin, "tablet-b", out var otherToken));
        Assert.True(service.ValidateToken(otherToken));

        // After 30s cooldown expires, tablet-a can pair again.
        time.Advance(TimeSpan.FromSeconds(20));
        Assert.False(service.IsLockedOut("tablet-a"));
        Assert.True(service.TryPair(service.CurrentPin, "tablet-a", out var unlockedToken));
        Assert.True(service.ValidateToken(unlockedToken));
    }

    [Fact]
    public void GlobalLockout_TriggersAcrossDistinctClientKeys()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var service = new LanPairingService(time, lockoutDuration: TimeSpan.FromSeconds(30));
        var wrongPin = service.CurrentPin == "000000" ? "111111" : "000000";

        for (var i = 0; i < LanPairingService.MaxGlobalFailedAttempts - 1; i++)
        {
            var attempt = service.AttemptPair(wrongPin, $"client-{i}");
            Assert.Equal(PairingOutcome.InvalidPin, attempt.Outcome);
        }

        var tenth = service.AttemptPair(wrongPin, "client-final");
        Assert.Equal(PairingOutcome.LockedOut, tenth.Outcome);
        Assert.True(service.IsLockedOut("brand-new-client"));
        Assert.False(service.TryPair(service.CurrentPin, "brand-new-client", out _));

        time.Advance(TimeSpan.FromSeconds(30));
        Assert.False(service.IsLockedOut("brand-new-client"));
        Assert.True(service.TryPair(service.CurrentPin, "brand-new-client", out var token));
        Assert.True(service.ValidateToken(token));
    }

    [Fact]
    public void RotatePin_Or_RevokeAll_InvalidatesOldTokens()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var service = new LanPairingService(time);

        var initialPin = service.CurrentPin;
        Assert.True(service.TryPair(initialPin, "tablet-1", out var token1));
        Assert.True(service.ValidateToken(token1));

        var rotatedPin = service.RotatePin();
        Assert.NotEqual(initialPin, rotatedPin);
        Assert.False(service.ValidateToken(token1));
        Assert.Equal(0, service.ActiveTokenCount);
        Assert.False(service.TryPair(initialPin, "tablet-1", out _));

        Assert.True(service.TryPair(rotatedPin, "tablet-1", out var token2));
        Assert.True(service.ValidateToken(token2));
        Assert.Equal(1, service.ActiveTokenCount);

        service.RevokeAll();
        Assert.False(service.ValidateToken(token2));
        Assert.Equal(0, service.ActiveTokenCount);
    }

    [Fact]
    public void ValidateToken_RejectsExpiredToken()
    {
        var time = new MutableTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var service = new LanPairingService(time, tokenLifetime: TimeSpan.FromMinutes(30));

        Assert.True(service.TryPair(service.CurrentPin, "tablet-1", out var token));
        Assert.True(service.ValidateToken(token));

        time.Advance(TimeSpan.FromMinutes(29));
        Assert.True(service.ValidateToken(token));

        time.Advance(TimeSpan.FromMinutes(1));
        Assert.False(service.ValidateToken(token));
        Assert.Equal(0, service.ActiveTokenCount);
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }
}
