using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace C5CNet.Core.Server;

/// <summary>
/// Result status of a LAN PIN pairing attempt (<c>ADR-018</c>).
/// </summary>
public enum PairingOutcome
{
    Success = 0,
    InvalidPin = 1,
    LockedOut = 2
}

/// <summary>
/// Detailed outcome of a LAN PIN pairing attempt.
/// </summary>
public sealed record PairingAttemptResult(
    PairingOutcome Outcome,
    string? Token = null,
    TimeSpan? RetryAfter = null)
{
    public bool Succeeded => Outcome == PairingOutcome.Success;
}

/// <summary>
/// Manages in-memory 6-digit LAN pairing PINs, brute-force cooldown lockouts,
/// and opaque 256-bit bearer session tokens (<c>ADR-018</c>).
/// Never persists secrets to disk or exposes the PIN/tokens in <see cref="ToString"/>.
/// </summary>
public sealed class LanPairingService
{
    public const int PinLength = 6;
    public const int MaxClientFailedAttempts = 5;
    public const int MaxGlobalFailedAttempts = 10;
    public static readonly TimeSpan DefaultLockoutDuration = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan DefaultTokenLifetime = TimeSpan.FromHours(12);

    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _lockoutDuration;
    private readonly TimeSpan _tokenLifetime;
    private readonly object _gate = new();
    private readonly Dictionary<string, DateTimeOffset> _tokensByHash = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ClientAttemptState> _clientAttempts = new(StringComparer.Ordinal);

    private string _currentPin;
    private int _globalFailureCount;
    private DateTimeOffset? _globalLockedUntil;

    public LanPairingService(
        TimeProvider? timeProvider = null,
        TimeSpan? lockoutDuration = null,
        TimeSpan? tokenLifetime = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _lockoutDuration = lockoutDuration ?? DefaultLockoutDuration;
        _tokenLifetime = tokenLifetime ?? DefaultTokenLifetime;

        if (_lockoutDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lockoutDuration), "Lockout duration must be positive.");
        }

        if (_tokenLifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(tokenLifetime), "Token lifetime must be positive.");
        }

        _currentPin = GeneratePin(previousPin: null);
    }

    /// <summary>
    /// Current in-memory 6-digit pairing PIN (for desktop UI display only; never expose over HTTP).
    /// </summary>
    public string CurrentPin
    {
        get
        {
            lock (_gate)
            {
                return _currentPin;
            }
        }
    }

    /// <summary>
    /// Number of currently active, non-expired paired LAN tokens.
    /// </summary>
    public int ActiveTokenCount
    {
        get
        {
            lock (_gate)
            {
                PruneExpiredTokensLocked(_timeProvider.GetUtcNow());
                return _tokensByHash.Count;
            }
        }
    }

    public string RotatePin()
    {
        lock (_gate)
        {
            _currentPin = GeneratePin(_currentPin);
            _tokensByHash.Clear();
            _clientAttempts.Clear();
            _globalFailureCount = 0;
            _globalLockedUntil = null;
            return _currentPin;
        }
    }

    public void RevokeAll()
    {
        lock (_gate)
        {
            _tokensByHash.Clear();
        }
    }

    public bool IsLockedOut(string? clientKey = null)
    {
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            return GetLockoutRemainingLocked(NormalizeClientKey(clientKey), now) is not null;
        }
    }

    public TimeSpan? GetLockoutRemaining(string? clientKey = null)
    {
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            return GetLockoutRemainingLocked(NormalizeClientKey(clientKey), now);
        }
    }

    public bool TryPair(string pin, string clientKey, out string? token)
    {
        var result = AttemptPair(pin, clientKey);
        token = result.Token;
        return result.Succeeded;
    }

    public PairingAttemptResult AttemptPair(string pin, string clientKey)
    {
        var normalizedClient = NormalizeClientKey(clientKey);
        var trimmedPin = (pin ?? string.Empty).Trim();

        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            PruneExpiredTokensLocked(now);

            var remaining = GetLockoutRemainingLocked(normalizedClient, now);
            if (remaining is not null)
            {
                return new PairingAttemptResult(PairingOutcome.LockedOut, RetryAfter: remaining);
            }

            if (VerifyPinConstantTime(trimmedPin, _currentPin))
            {
                _clientAttempts.Remove(normalizedClient);
                _globalFailureCount = 0;
                _globalLockedUntil = null;

                var rawToken = GenerateBearerToken();
                var tokenHash = HashToken(rawToken);
                _tokensByHash[tokenHash] = now + _tokenLifetime;

                return new PairingAttemptResult(PairingOutcome.Success, Token: rawToken);
            }

            return RecordFailedAttemptLocked(normalizedClient, now);
        }
    }

    public bool ValidateToken(string? bearerToken)
    {
        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            return false;
        }

        var tokenHash = HashToken(bearerToken);
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            if (!_tokensByHash.TryGetValue(tokenHash, out var expiresAt))
            {
                return false;
            }

            if (now >= expiresAt)
            {
                _tokensByHash.Remove(tokenHash);
                return false;
            }

            return true;
        }
    }

    public override string ToString()
    {
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            PruneExpiredTokensLocked(now);
            var lockedOut = GetLockoutRemainingLocked(null, now) is not null;
            return $"LanPairingService(ActiveTokens={_tokensByHash.Count}, GlobalLockedOut={lockedOut})";
        }
    }

    private PairingAttemptResult RecordFailedAttemptLocked(string normalizedClient, DateTimeOffset now)
    {
        if (!_clientAttempts.TryGetValue(normalizedClient, out var state))
        {
            state = new ClientAttemptState();
            _clientAttempts[normalizedClient] = state;
        }

        state.FailureCount++;
        _globalFailureCount++;

        TimeSpan? lockoutRemaining = null;
        if (state.FailureCount >= MaxClientFailedAttempts)
        {
            state.LockedUntil = now + _lockoutDuration;
            lockoutRemaining = _lockoutDuration;
        }

        if (_globalFailureCount >= MaxGlobalFailedAttempts)
        {
            _globalLockedUntil = now + _lockoutDuration;
            lockoutRemaining = _lockoutDuration;
        }

        return lockoutRemaining is not null
            ? new PairingAttemptResult(PairingOutcome.LockedOut, RetryAfter: lockoutRemaining)
            : new PairingAttemptResult(PairingOutcome.InvalidPin);
    }

    private TimeSpan? GetLockoutRemainingLocked(string? normalizedClient, DateTimeOffset now)
    {
        TimeSpan? remaining = null;

        if (_globalLockedUntil is not null)
        {
            if (now < _globalLockedUntil.Value)
            {
                remaining = _globalLockedUntil.Value - now;
            }
            else
            {
                _globalLockedUntil = null;
                _globalFailureCount = 0;
            }
        }

        if (normalizedClient is not null && _clientAttempts.TryGetValue(normalizedClient, out var state) && state.LockedUntil is not null)
        {
            if (now < state.LockedUntil.Value)
            {
                var clientRemaining = state.LockedUntil.Value - now;
                if (remaining is null || clientRemaining > remaining.Value)
                {
                    remaining = clientRemaining;
                }
            }
            else
            {
                _clientAttempts.Remove(normalizedClient);
            }
        }

        return remaining;
    }

    private void PruneExpiredTokensLocked(DateTimeOffset now)
    {
        if (_tokensByHash.Count == 0)
        {
            return;
        }

        List<string>? expired = null;
        foreach (var (hash, expiresAt) in _tokensByHash)
        {
            if (now >= expiresAt)
            {
                expired ??= new List<string>();
                expired.Add(hash);
            }
        }

        if (expired is not null)
        {
            foreach (var hash in expired)
            {
                _tokensByHash.Remove(hash);
            }
        }
    }

    private static bool VerifyPinConstantTime(string candidatePin, string expectedPin)
    {
        var candidateBytes = Encoding.UTF8.GetBytes(candidatePin);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedPin);
        return CryptographicOperations.FixedTimeEquals(candidateBytes, expectedBytes);
    }

    private static string GeneratePin(string? previousPin)
    {
        string pin;
        do
        {
            pin = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        }
        while (string.Equals(pin, previousPin, StringComparison.Ordinal));

        return pin;
    }

    private static string GenerateBearerToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private static string NormalizeClientKey(string? clientKey)
        => string.IsNullOrWhiteSpace(clientKey) ? "anonymous" : clientKey.Trim();

    private sealed class ClientAttemptState
    {
        public int FailureCount { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
    }
}
