using C5CNet.Core.Config;
using C5CNet.Core.Telemetry;
using Grpc.Core;
using Sc.Game.Telemetry.V1;
using Xunit;

namespace C5CNet.Core.Tests;

public sealed class TelemetryClientTests
{
    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("localhost", true)]
    [InlineData("LOCALHOST", true)]
    [InlineData("::1", true)]
    [InlineData("[::1]", true)]
    [InlineData("127.0.0.2", false)]
    [InlineData("192.168.1.50", false)]
    [InlineData("10.0.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("example.com", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    public void LoopbackGuard_AcceptsOnlyLoopbackByDefault(string? host, bool expected)
    {
        Assert.Equal(expected, LoopbackGuard.IsLoopbackHost(host));
    }

    [Fact]
    public void TelemetryClient_RejectsNonLoopbackHostByDefault()
    {
        var store = new InMemoryPassphraseStore("secret");

        Assert.Throws<ArgumentException>(() => new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "192.168.1.25", Port = 2942 }));

        Assert.Throws<ArgumentException>(() => new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "telemetry.example.com", Port = 2942 }));
    }

    [Fact]
    public void TelemetryClient_ConfiguresHttp2KeepAlive10Seconds()
    {
        using var handler = TelemetryClient.CreateHttpHandler();

        Assert.False(handler.UseProxy);
        Assert.True(handler.EnableMultipleHttp2Connections);
        Assert.Equal(TimeSpan.FromSeconds(10), handler.KeepAlivePingDelay);
    }

    [Fact]
    public async Task ReceivesMappedFramesFromFakeServer_AndSendsBearerMetadata()
    {
        const string sentinelSecret = "sc-alpha-505-secret";
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = sentinelSecret;

        var store = new InMemoryPassphraseStore(sentinelSecret);
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });

        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 101, GameTimeUnixMs = 1_700_000_000_000 },
            Game = new GameFrame { State = GameState.InGame, GameMode = "SC_Default" },
            Vehicle = new VehicleFrame
            {
                State = new VehicleState
                {
                    Name = "Aegis Gladius",
                    Type = VehicleType.Spaceship,
                    Flight = new VehicleFlight
                    {
                        Instruments = new VehicleFlightInstruments { Speed = 215.5f }
                    }
                }
            }
        });

        await client.StartAsync();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var frame = await client.Frames.ReadAsync(cts.Token);

        Assert.Equal(101UL, frame.Sequence);
        Assert.Equal("Aegis Gladius", frame.Flight?.ShipName);
        Assert.Equal(215.5f, frame.Flight?.SpeedMps);
        Assert.Equal(ConnectionState.ConnectedLive, client.State);
        Assert.Contains($"Bearer {sentinelSecret}", server.ReceivedAuthHeaders);
        Assert.DoesNotContain(sentinelSecret, client.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unauthenticated_TransitionsToAuthFailed_StopsHammering_AndResumesOnPassphraseUpdate()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "correct-passphrase";

        var store = new InMemoryPassphraseStore("wrong-passphrase");
        var stateMachine = new ConnectionStateMachine(
            initialBackoff: TimeSpan.FromMilliseconds(20),
            maxBackoff: TimeSpan.FromMilliseconds(50));

        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port },
            stateMachine);

        var authFailedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.StateChanged += (_, state) =>
        {
            if (state == ConnectionState.AuthFailed)
            {
                authFailedTcs.TrySetResult();
            }
        };

        await client.StartAsync();

        await authFailedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ConnectionState.AuthFailed, client.State);

        // Give the loop plenty of time relative to the 20ms backoff to prove it stopped hammering.
        await Task.Delay(250);
        Assert.Equal(1, server.StreamCallCount);

        // Updating passphrase wakes the client and connects cleanly.
        store.Save("correct-passphrase");
        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 202 },
            Game = new GameFrame { State = GameState.InGame }
        });

        client.NotifyPassphraseUpdated();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var frame = await client.Frames.ReadAsync(cts.Token);

        Assert.Equal(202UL, frame.Sequence);
        Assert.Equal(ConnectionState.ConnectedLive, client.State);
        Assert.Equal(2, server.StreamCallCount);
    }

    [Fact]
    public async Task ResourceExhausted_BacksOffWithoutAuthFailed_AndRecovers()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";
        server.QueueForcedFailure(StatusCode.ResourceExhausted);

        var store = new InMemoryPassphraseStore("valid-passphrase");
        var observedStates = new List<ConnectionState>();
        var stateGate = new object();

        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });

        client.StateChanged += (_, state) =>
        {
            lock (stateGate)
            {
                observedStates.Add(state);
            }
        };

        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 303 },
            Game = new GameFrame { State = GameState.InGame }
        });

        var startedAt = DateTimeOffset.UtcNow;
        await client.StartAsync();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var frame = await client.Frames.ReadAsync(cts.Token);
        var elapsed = DateTimeOffset.UtcNow - startedAt;

        Assert.Equal(303UL, frame.Sequence);
        Assert.Equal(ConnectionState.ConnectedLive, client.State);
        Assert.Equal(2, server.StreamCallCount);
        Assert.True(elapsed >= TimeSpan.FromMilliseconds(1400), $"Expected >= 1.5s throttle delay, got {elapsed}.");

        lock (stateGate)
        {
            Assert.Contains(ConnectionState.BackoffReconnecting, observedStates);
            Assert.DoesNotContain(ConnectionState.AuthFailed, observedStates);
        }
    }

    [Fact]
    public async Task DropOldestChannel_DropsOldestFramesWhenSlowConsumer()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "valid-passphrase";

        var store = new InMemoryPassphraseStore("valid-passphrase");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions
            {
                Host = "127.0.0.1",
                Port = server.Port,
                ChannelCapacity = 2
            });

        for (ulong seq = 1; seq <= 6; seq++)
        {
            server.EnqueueFrame(new TelemetryStreamResponse
            {
                Header = new FrameHeader { Sequence = seq },
                Game = new GameFrame { State = GameState.InGame }
            });
        }

        await client.StartAsync();

        // Wait until all 6 frames have been written by the server and processed by the client reader loop.
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while ((server.FramesWrittenCount < 6 || client.LatestFrame?.Sequence != 6UL) &&
               DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(15);
        }

        Assert.Equal(6, server.FramesWrittenCount);
        Assert.Equal(6UL, client.LatestFrame?.Sequence);

        var drained = new List<ulong?>();
        while (client.Frames.TryRead(out var item))
        {
            drained.Add(item.Sequence);
        }

        Assert.Equal(new ulong?[] { 5UL, 6UL }, drained);
    }

    [Fact]
    public async Task TrackedContractCache_PreservesDetailsAcrossFrames_AndResetsOnAuthFailed()
    {
        await using var server = await FakeTelemetryServer.StartAsync();
        server.ExpectedPassphrase = "phase-1-secret";

        var store = new InMemoryPassphraseStore("phase-1-secret");
        await using var client = new TelemetryClient(
            store,
            new TelemetryClientOptions { Host = "127.0.0.1", Port = server.Port });

        var authFailedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.StateChanged += (_, state) =>
        {
            if (state == ConnectionState.AuthFailed)
            {
                authFailedTcs.TrySetResult();
            }
        };

        // Frame 1 carries full contract details for revision 42.
        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 1 },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    PlayerName = "PilotOne",
                    TrackedContract = new ActorContract
                    {
                        Revision = 42,
                        Details = new ContractDetails
                        {
                            Title = "Clear Bunker",
                            CurrentObjective = new ContractObjective { Text = "Eliminate hostiles" }
                        }
                    }
                }
            }
        });

        // Frame 2 omits Details for the same revision 42.
        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 2 },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    PlayerName = "PilotOne",
                    TrackedContract = new ActorContract { Revision = 42 }
                }
            }
        });

        await client.StartAsync();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var frame1 = await client.Frames.ReadAsync(cts.Token);
        var frame2 = await client.Frames.ReadAsync(cts.Token);

        Assert.Equal("Clear Bunker", frame1.Actor?.TrackedContractTitle);
        Assert.Equal("Eliminate hostiles", frame1.Actor?.TrackedContractObjective);
        Assert.Equal("Clear Bunker", frame2.Actor?.TrackedContractTitle);
        Assert.Equal("Eliminate hostiles", frame2.Actor?.TrackedContractObjective);

        // Rotate passphrase on server and force reconnect -> AuthFailed must reset TrackedContractCache.
        server.ExpectedPassphrase = "phase-2-secret";
        server.CompleteCurrentStream();
        await authFailedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        store.Save("phase-2-secret");
        server.EnqueueFrame(new TelemetryStreamResponse
        {
            Header = new FrameHeader { Sequence = 3 },
            Actor = new ActorFrame
            {
                State = new ActorState
                {
                    PlayerName = "PilotOne",
                    TrackedContract = new ActorContract { Revision = 42 }
                }
            }
        });

        client.NotifyPassphraseUpdated();
        var frame3 = await client.Frames.ReadAsync(cts.Token);

        Assert.Equal(3UL, frame3.Sequence);
        Assert.Null(frame3.Actor?.TrackedContractTitle);
        Assert.Null(frame3.Actor?.TrackedContractObjective);
    }

    private sealed class InMemoryPassphraseStore : IPassphraseStore
    {
        private readonly object _gate = new();
        private string? _passphrase;

        public InMemoryPassphraseStore(string? initialPassphrase = null)
        {
            _passphrase = initialPassphrase;
        }

        public bool HasPassphrase
        {
            get
            {
                lock (_gate)
                {
                    return !string.IsNullOrWhiteSpace(_passphrase);
                }
            }
        }

        public void Save(string passphrase)
        {
            lock (_gate)
            {
                _passphrase = passphrase;
            }
        }

        public string? Load()
        {
            lock (_gate)
            {
                return _passphrase;
            }
        }

        public void Clear()
        {
            lock (_gate)
            {
                _passphrase = null;
            }
        }
    }
}
