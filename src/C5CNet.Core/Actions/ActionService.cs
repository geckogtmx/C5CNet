using C5CNet.Core.Telemetry;
using Grpc.Core;
using Sc.Game.Telemetry.V1;

namespace C5CNet.Core.Actions;

/// <summary>
/// Discovers allowed Star Citizen actions dynamically via <c>ListTriggerableActions</c>
/// and executes single, explicit user clicks via <c>TriggerGameAction</c> (§4 compliant).
/// </summary>
public sealed class ActionService : IDisposable
{
    public const uint MaxHoldMs = 10_000;

    private readonly TelemetryClient _telemetryClient;
    private readonly object _gate = new();
    private readonly Dictionary<string, ActionDescriptor> _actionsByName = new(StringComparer.Ordinal);
    private IReadOnlyList<ActionDescriptor> _cachedActions = Array.Empty<ActionDescriptor>();
    private string? _lastRefreshError;
    private bool _disposed;

    public ActionService(TelemetryClient telemetryClient)
    {
        ArgumentNullException.ThrowIfNull(telemetryClient);
        _telemetryClient = telemetryClient;
        _telemetryClient.StateChanged += OnTelemetryStateChanged;
    }

    public IReadOnlyList<ActionDescriptor> CachedActions
    {
        get
        {
            lock (_gate)
            {
                return _cachedActions;
            }
        }
    }

    public string? LastRefreshError
    {
        get
        {
            lock (_gate)
            {
                return _lastRefreshError;
            }
        }
    }

    public async Task<IReadOnlyList<ActionDescriptor>> RefreshActionsAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_telemetryClient.State == ConnectionState.AuthFailed)
        {
            ClearCache();
            return Array.Empty<ActionDescriptor>();
        }

        var headers = _telemetryClient.TryCreateAuthMetadata();
        if (headers is null)
        {
            ClearCache();
            return Array.Empty<ActionDescriptor>();
        }

        try
        {
            var response = await _telemetryClient.GrpcClient
                .ListTriggerableActionsAsync(
                    new ListTriggerableActionsRequest(),
                    headers,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var discovered = response.Actions
                .Where(a => !string.IsNullOrWhiteSpace(a.ActionName))
                .Select(a => new ActionDescriptor(a.ActionName, a.Category ?? string.Empty, a.Holdable))
                .ToArray();

            lock (_gate)
            {
                _actionsByName.Clear();
                var unique = new List<ActionDescriptor>(discovered.Length);
                foreach (var item in discovered)
                {
                    if (_actionsByName.TryAdd(item.ActionName, item))
                    {
                        unique.Add(item);
                    }
                }

                _cachedActions = unique.ToArray();
                _lastRefreshError = null;
                return _cachedActions;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(ex.Message, ex, cancellationToken);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unauthenticated)
        {
            ClearCache($"{ex.StatusCode}: {ex.Status.Detail}");
            _telemetryClient.NotifyExternalAuthFailure();
            return Array.Empty<ActionDescriptor>();
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
        {
            lock (_gate)
            {
                _lastRefreshError = $"{ex.StatusCode}: {ex.Status.Detail}";
            }
            return Array.Empty<ActionDescriptor>();
        }
        catch (RpcException ex)
        {
            ClearCache($"{ex.StatusCode}: {ex.Status.Detail}");
            return Array.Empty<ActionDescriptor>();
        }
    }

    public async Task<ActionResult> TriggerAsync(
        string actionId,
        ActionOrigin origin,
        uint? holdMs = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var safeActionId = actionId ?? string.Empty;

        if (origin != ActionOrigin.DirectUserClick)
        {
            return new ActionResult(
                ActionStatus.RejectedOrigin,
                safeActionId,
                "TriggerGameAction requires a direct, single user click.");
        }

        if (_telemetryClient.State == ConnectionState.AuthFailed)
        {
            ClearCache();
            return new ActionResult(
                ActionStatus.AuthFailed,
                safeActionId,
                "Telemetry authentication failed; update passphrase.");
        }

        if (string.IsNullOrWhiteSpace(actionId))
        {
            return new ActionResult(
                ActionStatus.UnknownAction,
                string.Empty,
                "Action ID is required.");
        }

        ActionDescriptor? descriptor;
        lock (_gate)
        {
            _actionsByName.TryGetValue(actionId, out descriptor);
        }

        if (descriptor is null)
        {
            return new ActionResult(
                ActionStatus.UnknownAction,
                actionId,
                "Action is not in the live triggerable actions whitelist.");
        }

        if (holdMs is > 0 && !descriptor.Holdable)
        {
            return new ActionResult(
                ActionStatus.HoldNotAllowed,
                descriptor.ActionName,
                "Hold duration is only allowed for holdable actions.");
        }

        var headers = _telemetryClient.TryCreateAuthMetadata();
        if (headers is null)
        {
            return new ActionResult(
                ActionStatus.Disconnected,
                descriptor.ActionName,
                "No telemetry passphrase is configured.");
        }

        var request = new TriggerGameActionRequest
        {
            ActionName = descriptor.ActionName
        };

        if (holdMs is > 0)
        {
            request.HoldMs = Math.Min(holdMs.Value, MaxHoldMs);
        }

        try
        {
            var response = await _telemetryClient.GrpcClient
                .TriggerGameActionAsync(request, headers, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var status = MapStatus(response.Status);
            var message = string.IsNullOrWhiteSpace(response.Message) ? null : response.Message;
            return new ActionResult(status, descriptor.ActionName, message);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(ex.Message, ex, cancellationToken);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unauthenticated)
        {
            ClearCache();
            _telemetryClient.NotifyExternalAuthFailure();
            return new ActionResult(ActionStatus.AuthFailed, descriptor.ActionName, "Telemetry authentication failed.");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
        {
            return new ActionResult(ActionStatus.RateLimited, descriptor.ActionName, "Telemetry service rate-limited.");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
        {
            ClearCache();
            return new ActionResult(ActionStatus.Disconnected, descriptor.ActionName, "Telemetry service unavailable.");
        }
        catch (RpcException ex)
        {
            return new ActionResult(ActionStatus.Failed, descriptor.ActionName, ex.Status.StatusCode.ToString());
        }
    }

    public void ClearCache() => ClearCache(null);

    private void ClearCache(string? refreshError)
    {
        lock (_gate)
        {
            _actionsByName.Clear();
            _cachedActions = Array.Empty<ActionDescriptor>();
            _lastRefreshError = refreshError;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _telemetryClient.StateChanged -= OnTelemetryStateChanged;
        ClearCache();
    }

    private void OnTelemetryStateChanged(object? sender, ConnectionState state)
    {
        if (state is ConnectionState.Disconnected or ConnectionState.AuthFailed or ConnectionState.BackoffReconnecting)
        {
            ClearCache();
        }
    }

    private static ActionStatus MapStatus(TriggerGameActionStatus status) => status switch
    {
        TriggerGameActionStatus.Ok => ActionStatus.Ok,
        TriggerGameActionStatus.UnknownAction => ActionStatus.UnknownAction,
        TriggerGameActionStatus.MapInactive => ActionStatus.MapInactive,
        TriggerGameActionStatus.RateLimited => ActionStatus.RateLimited,
        TriggerGameActionStatus.Failed => ActionStatus.Failed,
        TriggerGameActionStatus.HoldNotAllowed => ActionStatus.HoldNotAllowed,
        TriggerGameActionStatus.Filtered => ActionStatus.Filtered,
        _ => ActionStatus.Unspecified
    };
}
