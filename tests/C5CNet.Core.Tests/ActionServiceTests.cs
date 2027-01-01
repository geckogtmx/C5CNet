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

    [Fact]
    public async Task StreamDeckPress_And_PairedLanTap_Succeed()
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

        var streamDeckResult = await service.TriggerAsync("v_lights", ActionOrigin.StreamDeckPress);
        var lanTapResult = await service.TriggerAsync("v_invoke_ping", ActionOrigin.PairedLanTap, holdMs: 450);

        Assert.True(streamDeckResult.Succeeded);
        Assert.Equal(ActionStatus.Ok, streamDeckResult.Status);
        Assert.True(lanTapResult.Succeeded);
        Assert.Equal(ActionStatus.Ok, lanTapResult.Status);
        Assert.Equal(2, server.TriggerActionCallCount);
        Assert.Equal("v_lights", server.ReceivedTriggerRequests[0].ActionName);
        Assert.False(server.ReceivedTriggerRequests[0].HasHoldMs);
        Assert.Equal("v_invoke_ping", server.ReceivedTriggerRequests[1].ActionName);
        Assert.Equal(450u, server.ReceivedTriggerRequests[1].HoldMs);
    }

    [Theory]
    [InlineData(ActionOrigin.Unknown)]
    [InlineData(ActionOrigin.AutomatedLoop)]
    [InlineData(ActionOrigin.BackgroundTimer)]
    [InlineData((ActionOrigin)999)]
    public async Task UnknownOrigin_Rejected(ActionOrigin origin)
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
    public async Task HoldMs_ClampedToTenSeconds()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_invoke_ping", Category = "Vehicle", Holdable = true });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        var minHold = await service.TriggerAsync("v_invoke_ping", ActionOrigin.StreamDeckPress, holdMs: 1);
        var midHold = await service.TriggerAsync("v_invoke_ping", ActionOrigin.PairedLanTap, holdMs: 750);
        var exactMaxHold = await service.TriggerAsync("v_invoke_ping", ActionOrigin.DirectUserClick, holdMs: 10_000);
        var clampedHold = await service.TriggerAsync("v_invoke_ping", ActionOrigin.StreamDeckPress, holdMs: 60_000);

        Assert.True(minHold.Succeeded);
        Assert.True(midHold.Succeeded);
        Assert.True(exactMaxHold.Succeeded);
        Assert.True(clampedHold.Succeeded);
        Assert.Equal(4, server.TriggerActionCallCount);
        Assert.Equal(1u, server.ReceivedTriggerRequests[0].HoldMs);
        Assert.Equal(750u, server.ReceivedTriggerRequests[1].HoldMs);
        Assert.Equal(10_000u, server.ReceivedTriggerRequests[2].HoldMs);
        Assert.Equal(10_000u, server.ReceivedTriggerRequests[3].HoldMs);
    }

    [Fact]
    public async Task ActiveHold_RejectsConcurrentTriggerAsRateLimited()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_invoke_ping", Category = "Vehicle", Holdable = true },
            new TriggerableAction { ActionName = "v_lights", Category = "Vehicle", Holdable = false });

        using var pingHoldEntered = new ManualResetEventSlim(false);
        using var releasePingHold = new ManualResetEventSlim(false);

        server.TriggerHandler = request =>
        {
            if (request.ActionName == "v_invoke_ping")
            {
                pingHoldEntered.Set();
                releasePingHold.Wait(TimeSpan.FromSeconds(5));
            }

            return new TriggerGameActionResponse { Status = TriggerGameActionStatus.Ok };
        };

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        await service.RefreshActionsAsync();

        try
        {
            var firstHoldTask = service.TriggerAsync("v_invoke_ping", ActionOrigin.StreamDeckPress, holdMs: 1_500);
            Assert.True(pingHoldEntered.Wait(TimeSpan.FromSeconds(5)));

            // Overlapping repeat (both hold and tap) on the same action is blocked locally as RateLimited.
            var concurrentHold = await service.TriggerAsync("v_invoke_ping", ActionOrigin.PairedLanTap, holdMs: 500);
            var concurrentTap = await service.TriggerAsync("v_invoke_ping", ActionOrigin.DirectUserClick);

            Assert.False(concurrentHold.Succeeded);
            Assert.Equal(ActionStatus.RateLimited, concurrentHold.Status);
            Assert.False(concurrentTap.Succeeded);
            Assert.Equal(ActionStatus.RateLimited, concurrentTap.Status);

            // Different action is unaffected by the per-action hold lock.
            var otherAction = await service.TriggerAsync("v_lights", ActionOrigin.DirectUserClick);
            Assert.True(otherAction.Succeeded);
            Assert.Equal(2, server.TriggerActionCallCount);

            releasePingHold.Set();
            var firstResult = await firstHoldTask.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(firstResult.Succeeded);

            // Once the active hold completes, triggering the same action succeeds again.
            var followUp = await service.TriggerAsync("v_invoke_ping", ActionOrigin.DirectUserClick, holdMs: 250);
            Assert.True(followUp.Succeeded);
            Assert.Equal(3, server.TriggerActionCallCount);
        }
        finally
        {
            releasePingHold.Set();
        }
    }

    [Fact]
    public async Task GetGroupedActions_GroupsByCategoryAndMatchesCatalogToggleIds()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.SetTriggerableActions(
            new TriggerableAction { ActionName = "v_weapon_gimbals_state_toggle", Category = "Weapons", Holdable = false },
            new TriggerableAction { ActionName = "v_ifcs_vector_decoupling_toggle", Category = "Flight", Holdable = false },
            new TriggerableAction { ActionName = "v_light_amplification_toggle", Category = "Flight", Holdable = false },
            new TriggerableAction { ActionName = "v_invoke_ping", Category = "", Holdable = true });

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });
        using var service = new ActionService(client);

        Assert.Empty(service.GetGroupedActions());

        await service.RefreshActionsAsync();
        var groups = service.GetGroupedActions();

        Assert.Equal(3, groups.Count);
        Assert.Equal("Flight", groups[0].Category);
        Assert.Equal("Uncategorized", groups[1].Category);
        Assert.Equal("Weapons", groups[2].Category);

        var flightGroup = groups[0];
        Assert.Equal(2, flightGroup.Actions.Count);
        Assert.Equal("v_ifcs_vector_decoupling_toggle", flightGroup.Actions[0].ActionName);
        Assert.Equal(["ifcs_coupled"], flightGroup.Actions[0].ToggleFieldIds);
        Assert.Equal("v_light_amplification_toggle", flightGroup.Actions[1].ActionName);
        Assert.Equal(["light_amp"], flightGroup.Actions[1].ToggleFieldIds);

        var uncategorizedGroup = groups[1];
        var ping = Assert.Single(uncategorizedGroup.Actions);
        Assert.Equal("v_invoke_ping", ping.ActionName);
        Assert.True(ping.Holdable);
        Assert.Empty(ping.ToggleFieldIds);

        var weaponsGroup = groups[2];
        var gimbal = Assert.Single(weaponsGroup.Actions);
        Assert.Equal("v_weapon_gimbals_state_toggle", gimbal.ActionName);
        Assert.Equal(["wpn_gimbal"], gimbal.ToggleFieldIds);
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
