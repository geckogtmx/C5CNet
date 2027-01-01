using System.Collections.Concurrent;
using System.Net;
using System.Threading.Channels;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sc.Game.Telemetry.V1;

namespace C5CNet.Core.Tests;

/// <summary>
/// In-process Kestrel gRPC server implementing <see cref="GameTelemetryService"/>
/// strictly for offline automated tests.
/// </summary>
public sealed class FakeTelemetryServer : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentQueue<StatusCode> _forcedFailures = new();
    private readonly ConcurrentQueue<string> _receivedAuthHeaders = new();
    private readonly ConcurrentQueue<TriggerGameActionRequest> _receivedTriggerRequests = new();
    private readonly object _streamGate = new();
    private readonly List<TriggerableAction> _triggerableActions = new();
    private Channel<TelemetryStreamResponse> _outgoingFrames = CreateUnboundedChannel();

    private int _streamCallCount;
    private int _framesWrittenCount;
    private int _listActionsCallCount;
    private int _triggerActionCallCount;

    private FakeTelemetryServer(WebApplication app, int port)
    {
        _app = app;
        Port = port;
        Address = new Uri($"http://127.0.0.1:{port}");
    }

    public int Port { get; }
    public Uri Address { get; }
    public string? ExpectedPassphrase { get; set; } = "test-passphrase";
    public bool CompleteStreamWhenDrained { get; set; }
    public int StreamCallCount => Volatile.Read(ref _streamCallCount);
    public int FramesWrittenCount => Volatile.Read(ref _framesWrittenCount);
    public int ListActionsCallCount => Volatile.Read(ref _listActionsCallCount);
    public int TriggerActionCallCount => Volatile.Read(ref _triggerActionCallCount);
    public IReadOnlyList<string> ReceivedAuthHeaders => _receivedAuthHeaders.ToArray();
    public IReadOnlyList<TriggerGameActionRequest> ReceivedTriggerRequests => _receivedTriggerRequests.ToArray();
    public Func<TriggerGameActionRequest, TriggerGameActionResponse>? TriggerHandler { get; set; }

    public static async Task<FakeTelemetryServer> StartAsync(CancellationToken cancellationToken = default)
    {
        var holder = new ServerStateHolder();
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, 0, listenOptions =>
            {
                listenOptions.Protocols = HttpProtocols.Http2;
            });
        });
        builder.Services.AddGrpc();
        builder.Services.AddSingleton(holder);

        var app = builder.Build();
        app.MapGrpcService<FakeGameTelemetryService>();
        await app.StartAsync(cancellationToken).ConfigureAwait(false);

        var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
        var firstAddress = addresses?.Addresses.FirstOrDefault()
            ?? throw new InvalidOperationException("FakeTelemetryServer failed to bind a loopback address.");
        var port = new Uri(firstAddress).Port;

        var server = new FakeTelemetryServer(app, port);
        holder.Server = server;
        return server;
    }

    public void QueueForcedFailure(StatusCode statusCode)
        => _forcedFailures.Enqueue(statusCode);

    public void SetTriggerableActions(params TriggerableAction[] actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        lock (_streamGate)
        {
            _triggerableActions.Clear();
            _triggerableActions.AddRange(actions);
        }
    }

    public void EnqueueFrame(TelemetryStreamResponse frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        lock (_streamGate)
        {
            _outgoingFrames.Writer.TryWrite(frame);
        }
    }

    public void CompleteCurrentStream()
    {
        lock (_streamGate)
        {
            _outgoingFrames.Writer.TryComplete();
            _outgoingFrames = CreateUnboundedChannel();
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (_streamGate)
        {
            _outgoingFrames.Writer.TryComplete();
        }

        await _app.StopAsync().ConfigureAwait(false);
        await _app.DisposeAsync().ConfigureAwait(false);
    }

    private ChannelReader<TelemetryStreamResponse> AcquireOutgoingReader()
    {
        lock (_streamGate)
        {
            if (_outgoingFrames.Reader.Completion.IsCompleted)
            {
                _outgoingFrames = CreateUnboundedChannel();
            }

            return _outgoingFrames.Reader;
        }
    }

    private void RecordStreamCall(ServerCallContext context)
    {
        Interlocked.Increment(ref _streamCallCount);
        RecordAuthHeader(context);
    }

    private void RecordAuthHeader(ServerCallContext context)
    {
        var auth = context.RequestHeaders.GetValue("authorization");
        if (auth is not null)
        {
            _receivedAuthHeaders.Enqueue(auth);
        }
    }

    private IReadOnlyList<TriggerableAction> SnapshotTriggerableActions()
    {
        lock (_streamGate)
        {
            return _triggerableActions.ToArray();
        }
    }

    private TriggerGameActionResponse HandleTriggerAction(TriggerGameActionRequest request)
    {
        Interlocked.Increment(ref _triggerActionCallCount);
        _receivedTriggerRequests.Enqueue(request.Clone());

        if (TriggerHandler is not null)
        {
            return TriggerHandler(request);
        }

        return new TriggerGameActionResponse
        {
            Status = TriggerGameActionStatus.Ok
        };
    }

    private void RecordListActionsCall(ServerCallContext context)
    {
        Interlocked.Increment(ref _listActionsCallCount);
        RecordAuthHeader(context);
    }

    private void ValidateCallOrThrow(ServerCallContext context)
    {
        if (_forcedFailures.TryDequeue(out var forced))
        {
            throw new RpcException(new Status(forced, $"Forced test failure: {forced}"));
        }

        if (ExpectedPassphrase is null)
        {
            return;
        }

        var auth = context.RequestHeaders.GetValue("authorization");
        var expectedHeader = $"Bearer {ExpectedPassphrase}";
        if (!string.Equals(auth, expectedHeader, StringComparison.Ordinal))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Missing or invalid passphrase."));
        }
    }

    private void IncrementFramesWritten()
        => Interlocked.Increment(ref _framesWrittenCount);

    private static Channel<TelemetryStreamResponse> CreateUnboundedChannel()
        => Channel.CreateUnbounded<TelemetryStreamResponse>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = false
        });

    public sealed class ServerStateHolder
    {
        public FakeTelemetryServer? Server { get; set; }
    }

    public sealed class FakeGameTelemetryService : GameTelemetryService.GameTelemetryServiceBase
    {
        private readonly ServerStateHolder _holder;

        public FakeGameTelemetryService(ServerStateHolder holder)
        {
            _holder = holder;
        }

        public override async Task TelemetryStream(
            TelemetryStreamRequest request,
            IServerStreamWriter<TelemetryStreamResponse> responseStream,
            ServerCallContext context)
        {
            var server = _holder.Server
                ?? throw new RpcException(new Status(StatusCode.Unavailable, "Server initializing."));

            server.RecordStreamCall(context);
            server.ValidateCallOrThrow(context);

            var reader = server.AcquireOutgoingReader();

            if (server.CompleteStreamWhenDrained)
            {
                while (reader.TryRead(out var frame))
                {
                    await responseStream.WriteAsync(frame, context.CancellationToken).ConfigureAwait(false);
                    server.IncrementFramesWritten();
                }

                return;
            }

            await foreach (var frame in reader.ReadAllAsync(context.CancellationToken).ConfigureAwait(false))
            {
                await responseStream.WriteAsync(frame, context.CancellationToken).ConfigureAwait(false);
                server.IncrementFramesWritten();
            }
        }

        public override Task<ListTriggerableActionsResponse> ListTriggerableActions(
            ListTriggerableActionsRequest request,
            ServerCallContext context)
        {
            var server = _holder.Server
                ?? throw new RpcException(new Status(StatusCode.Unavailable, "Server initializing."));

            server.RecordListActionsCall(context);
            server.ValidateCallOrThrow(context);

            var response = new ListTriggerableActionsResponse();
            response.Actions.AddRange(server.SnapshotTriggerableActions());
            return Task.FromResult(response);
        }

        public override Task<TriggerGameActionResponse> TriggerGameAction(
            TriggerGameActionRequest request,
            ServerCallContext context)
        {
            var server = _holder.Server
                ?? throw new RpcException(new Status(StatusCode.Unavailable, "Server initializing."));

            server.RecordAuthHeader(context);
            server.ValidateCallOrThrow(context);

            return Task.FromResult(server.HandleTriggerAction(request));
        }
    }
}
