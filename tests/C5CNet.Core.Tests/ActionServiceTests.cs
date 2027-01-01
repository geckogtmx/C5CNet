using C5CNet.Core.Actions;
using C5CNet.Core.Config;
using C5CNet.Core.Telemetry;
using Grpc.Core;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class ActionServiceTests
{
    [Fact]
    public async Task RefreshActionsAsync_DiscoversAndCachesActions_AndSendsBearerMetadata()
    {
        const string secret = "action-test-secret";
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = secret;
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false },
            new TriggerableAction { ActionName = "v_invoke_ping", Category = "Vehicle", Holdable = true });

        var store = new InMemoryPassphraseStore(secret);
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        var discovered = await service.RefreshActionsAsync();

        Assert.Equal(2, discovered.Count);
        Assert.Equal(new ActionDescriptor("v_lights", "Vehicle", false), discovered[0]);
        Assert.Equal(new ActionDescriptor("v_invoke_ping", "Vehicle", true), discovered[1]);
        Assert.Equal(discovered, service.CachedActions);
        Assert.Equal(1, server.ListActionsCallCount);
        Assert.Contains($"Bearer {secret}", server.ReceivedAuthHeaders);
    }

    [Fact]
    public async Task RefreshActionsAsync_ClearsCacheOnDisconnectAndAuthFailed()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "good-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var store = new InMemoryPassphraseStore("good-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        var connectedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.StateChanged += (_, state) =>
        {
            if (state == ConnectionState.ConnectedLive)
            {
                connectedTcs.TrySetResult();
            }
        };

        server.EnqueueFrame(new TelemetryStreamResponse { Game = new GameFrame { State = GameState.InGame } });
        await client.StartAsync();
        await connectedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await service.RefreshActionsAsync();
        Assert.Single(service.CachedActions);

        // Disconnecting clears the action cache.
        await client.StopAsync();
        Assert.Empty(service.CachedActions);

        // Re-populate cache, then trigger UNAUTHENTICATED -> clears cache and transitions client to AuthFailed.
        await service.RefreshActionsAsync();
        Assert.Single(service.CachedActions);

        server.ExpectedPassphrase = "rotated-passphrase";
        var failedResult = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick);

        Assert.Equal(ActionStatus.AuthFailed, failedResult.Status);
        Assert.Equal(ConnectionState.AuthFailed, client.State);
        Assert.Empty(service.CachedActions);
    }

    [Fact]
    public async Task TriggerAsync_ValidClick_InvokesOnce_AndClampsHoldMsTo10000()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false },
            new TriggerableAction { ActionName = "v_invoke_ping", Category = "Vehicle", Holdable = true });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var tapResult = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick);
        var zeroHoldResult = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick, holdMs: 0);
        var clampedHoldResult = await service.TriggerAsync("v_invoke_ping", ActionOrigin.DirectUserClick, holdMs: 25_000);

        Assert.True(tapResult.Succeeded);
        Assert.Equal(ActionStatus.Ok, tapResult.Status);
        Assert.True(zeroHoldResult.Succeeded);
        Assert.True(clampedHoldResult.Succeeded);
        Assert.Equal(3, server.TriggerActionCallCount);

        var requests = server.ReceivedTriggerRequests;
        Assert.Equal("v_lights", requests[0].ActionName);
        Assert.False(requests[0].HasHoldMs);
        Assert.Equal("v_lights", requests[1].ActionName);
        Assert.False(requests[1].HasHoldMs);
        Assert.Equal("v_invoke_ping", requests[2].ActionName);
        Assert.True(requests[2].HasHoldMs);
        Assert.Equal(ActionService.MaxHoldMs, requests[2].HoldMs);
    }

    [Theory]
    [InlineData(ActionOrigin.Unknown)]
    [InlineData(ActionOrigin.AutomatedLoop)]
    [InlineData(ActionOrigin.BackgroundTimer)]
    public async Task TriggerAsync_NonDirectUserClickOrigin_RejectedWithoutCallingServer(ActionOrigin origin)
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var result = await service.TriggerAsync("v_lights", origin);

        Assert.False(result.Succeeded);
        Assert.Equal(ActionStatus.RejectedOrigin, result.Status);
        Assert.Equal(0, server.TriggerActionCallCount);
    }

    [Fact]
    public async Task TriggerAsync_UnknownActionId_RejectedWithoutCallingServer()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var result = await service.TriggerAsync("v_not_discovered", ActionOrigin.DirectUserClick);

        Assert.False(result.Succeeded);
        Assert.Equal(ActionStatus.UnknownAction, result.Status);
        Assert.Equal(0, server.TriggerActionCallCount);
    }

    [Fact]
    public async Task TriggerAsync_HoldMsOnNonHoldableAction_RejectedWithoutCallingServer()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var result = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick, holdMs: 500);

        Assert.False(result.Succeeded);
        Assert.Equal(ActionStatus.HoldNotAllowed, result.Status);
        Assert.Equal(0, server.TriggerActionCallCount);
    }

    [Theory]
    [InlineData(TriggerGameActionStatus.Ok, ActionStatus.Ok, true)]
    [InlineData(TriggerGameActionStatus.UnknownAction, ActionStatus.UnknownAction, false)]
    [InlineData(TriggerGameActionStatus.MapInactive, ActionStatus.MapInactive, false)]
    [InlineData(TriggerGameActionStatus.RateLimited, ActionStatus.RateLimited, false)]
    [InlineData(TriggerGameActionStatus.Failed, ActionStatus.Failed, false)]
    [InlineData(TriggerGameActionStatus.HoldNotAllowed, ActionStatus.HoldNotAllowed, false)]
    [InlineData(TriggerGameActionStatus.Filtered, ActionStatus.Filtered, false)]
    [InlineData(TriggerGameActionStatus.Unspecified, ActionStatus.Unspecified, false)]
    public async Task TriggerAsync_MapsAllSevenGameStatuses_AndUnspecified(
        TriggerGameActionStatus protoStatus,
        ActionStatus expectedStatus,
        bool expectedSucceeded)
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_invoke_ping", Category = "Vehicle", Holdable = true });
        server.TriggerHandler = _ => new TriggerGameActionResponse
        {
            Status = protoStatus,
            Message = $"status:{protoStatus}"
        };

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var result = await service.TriggerAsync("v_invoke_ping", ActionOrigin.DirectUserClick, holdMs: 250);

        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal(expectedSucceeded, result.Succeeded);
        Assert.Equal($"status:{protoStatus}", result.Message);
        Assert.Equal(1, server.TriggerActionCallCount);
    }

    [Theory]
    [InlineData(TriggerGameActionStatus.RateLimited, ActionStatus.RateLimited)]
    [InlineData(TriggerGameActionStatus.Failed, ActionStatus.Failed)]
    public async Task TriggerAsync_DoesNotAutoRetryOnRateLimitedOrFailed(
        TriggerGameActionStatus protoStatus,
        ActionStatus expectedStatus)
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });
        server.TriggerHandler = _ => new TriggerGameActionResponse { Status = protoStatus };

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var result = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick);

        Assert.Equal(expectedStatus, result.Status);
        Assert.Equal(1, server.TriggerActionCallCount);
    }

    [Fact]
    public async Task TriggerAsync_Unavailable_ReturnsDisconnected_AndClearsCache()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();
        Assert.Single(service.CachedActions);

        server.QueueForcedFailure(StatusCode.Unavailable);
        var result = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick);

        Assert.Equal(ActionStatus.Disconnected, result.Status);
        Assert.Empty(service.CachedActions);
    }

    private sealed class InMemoryPassphraseStore : IPassphraseStore
    {
        private string? _passphrase;

        public InMemoryPassphraseStore(string? passphrase)
        {
            _passphrase = passphrase;
        }

        public bool HasPassphrase => !string.IsNullOrWhiteSpace(_passphrase);
        public void Save(string passphrase) => _passphrase = passphrase;
        public string? Load() => _passphrase;
        public void Clear() => _passphrase = null;
    }
}
