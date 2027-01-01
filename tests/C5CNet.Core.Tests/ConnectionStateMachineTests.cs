using C5CNet.Core.Telemetry;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class ConnectionStateMachineTests
{
    [Fact]
    public void Unauthenticated_StopsRetries()
    {
        var sm = new ConnectionStateMachine();
        sm.StartConnecting();

        var transition = sm.HandleFailure(ConnectionFailureKind.Unauthenticated);

        Assert.Equal(ConnectionState.AuthFailed, transition.State);
        Assert.Equal(ConnectionState.AuthFailed, sm.CurrentState);
        Assert.False(transition.ShouldRetry);
        Assert.Equal(TimeSpan.Zero, transition.RetryDelay);
    }

    [Fact]
    public void ResourceExhausted_DoesNotBecomeAuthFailed()
    {
        var sm = new ConnectionStateMachine();
        sm.StartConnecting();

        var transition = sm.HandleFailure(ConnectionFailureKind.ResourceExhausted);

        Assert.Equal(ConnectionState.BackoffReconnecting, transition.State);
        Assert.NotEqual(ConnectionState.AuthFailed, sm.CurrentState);
        Assert.True(transition.ShouldRetry);
        Assert.True(transition.RetryDelay >= TimeSpan.FromMilliseconds(1500));
    }

    [Fact]
    public void Unavailable_BacksOffToCap()
    {
        var sm = new ConnectionStateMachine();

        var t1 = sm.HandleFailure(ConnectionFailureKind.Unavailable);
        var t2 = sm.HandleFailure(ConnectionFailureKind.Unavailable);
        var t3 = sm.HandleFailure(ConnectionFailureKind.Unavailable);
        var t4 = sm.HandleFailure(ConnectionFailureKind.Unavailable);
        var t5 = sm.HandleFailure(ConnectionFailureKind.Unavailable);

        Assert.Equal(TimeSpan.FromSeconds(1), t1.RetryDelay);
        Assert.Equal(TimeSpan.FromSeconds(2), t2.RetryDelay);
        Assert.Equal(TimeSpan.FromSeconds(4), t3.RetryDelay);
        Assert.Equal(TimeSpan.FromSeconds(5), t4.RetryDelay);
        Assert.Equal(TimeSpan.FromSeconds(5), t5.RetryDelay);
        Assert.All(new[] { t1, t2, t3, t4, t5 }, t =>
        {
            Assert.Equal(ConnectionState.BackoffReconnecting, t.State);
            Assert.True(t.ShouldRetry);
        });

        // MarkConnected resets the backoff counter
        sm.MarkConnected();
        Assert.Equal(ConnectionState.ConnectedLive, sm.CurrentState);
        var afterDrop = sm.HandleFailure(ConnectionFailureKind.StreamDropped);
        Assert.Equal(TimeSpan.FromSeconds(1), afterDrop.RetryDelay);
    }

    [Fact]
    public void PassphraseUpdated_ResetsFromAuthFailed()
    {
        var sm = new ConnectionStateMachine();
        sm.StartConnecting();
        sm.HandleFailure(ConnectionFailureKind.Unauthenticated);
        Assert.Equal(ConnectionState.AuthFailed, sm.CurrentState);

        var reset = sm.PassphraseUpdated();

        Assert.Equal(ConnectionState.Disconnected, reset.State);
        Assert.Equal(ConnectionState.Disconnected, sm.CurrentState);
        Assert.True(reset.ShouldRetry);
        Assert.Equal(TimeSpan.Zero, reset.RetryDelay);

        var next = sm.StartConnecting();
        Assert.Equal(ConnectionState.Connecting, next.State);
    }
}
