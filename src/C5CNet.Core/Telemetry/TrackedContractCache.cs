using Sc.Game.Telemetry.V1;

namespace C5CNet.Core.Telemetry;

/// <summary>
/// Caches <see cref="ContractDetails"/> keyed by <c>revision</c> because
/// <c>sc.game.telemetry.v1</c> sends <c>details</c> only once per revision and
/// omits it on subsequent frames of the same revision.
/// </summary>
public sealed class TrackedContractCache
{
    private readonly object _gate = new();
    private ulong? _cachedRevision;
    private ContractDetails? _cachedDetails;

    public ContractDetails? Resolve(ActorContract? trackedContract)
    {
        lock (_gate)
        {
            if (trackedContract is null)
            {
                _cachedRevision = null;
                _cachedDetails = null;
                return null;
            }

            if (trackedContract.Details is not null)
            {
                _cachedRevision = trackedContract.Revision;
                _cachedDetails = trackedContract.Details;
                return _cachedDetails;
            }

            if (_cachedRevision == trackedContract.Revision && _cachedDetails is not null)
            {
                return _cachedDetails;
            }

            _cachedRevision = null;
            _cachedDetails = null;
            return null;
        }
    }

    public void Reset()
    {
        lock (_gate)
        {
            _cachedRevision = null;
            _cachedDetails = null;
        }
    }
}
