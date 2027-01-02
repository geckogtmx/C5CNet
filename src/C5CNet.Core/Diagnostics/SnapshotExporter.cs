using System.Text.Json;
using System.Text.RegularExpressions;
using C5CNet.Core.Telemetry;

namespace C5CNet.Core.Diagnostics;

public sealed record SnapshotExportInput(
    TelemetryFrame? LatestFrame,
    IReadOnlyList<string>? DiscoveredActionIds,
    DiagnosticsSummary? DiagnosticsSummary,
    string? PassphraseToRedact = null);

/// <summary>
/// Exports redacted JSON diagnostic snapshots to <c>snapshots/snapshot-&lt;utc&gt;.json</c>
/// (<c>MOD-01 AC-04</c>). Never includes passphrases, auth headers, or local user profile paths.
/// </summary>
public sealed partial class SnapshotExporter
{
    public const string SdkPinReference = "third_party/starcitizen-sdk/PIN.md";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _snapshotsDirectory;
    private readonly TimeProvider _timeProvider;

    public SnapshotExporter(string snapshotsDirectory, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotsDirectory);
        _snapshotsDirectory = snapshotsDirectory;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Export(SnapshotExportInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        Directory.CreateDirectory(_snapshotsDirectory);

        var nowUtc = _timeProvider.GetUtcNow();
        var payload = new
        {
            ExportedAtUtc = nowUtc,
            PatchStamp = TelemetryFrame.PinnedPatchStamp,
            SdkShaRef = SdkPinReference,
            SchemaVersion = TelemetryFrame.CurrentSchemaVersion,
            DiscoveredActionIds = input.DiscoveredActionIds ?? Array.Empty<string>(),
            DiagnosticsSummary = input.DiagnosticsSummary,
            LatestFrame = input.LatestFrame
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var redacted = Redact(json, input.PassphraseToRedact);

        var fileName = $"snapshot-{nowUtc:yyyyMMddTHHmmssfffZ}.json";
        var outputPath = Path.Combine(_snapshotsDirectory, fileName);
        File.WriteAllText(outputPath, redacted);
        return outputPath;
    }

    public static string Redact(string content, string? passphraseToRedact = null)
    {
        var result = content;

        if (!string.IsNullOrWhiteSpace(passphraseToRedact))
        {
            var trimmed = passphraseToRedact.Trim();
            result = RedactLiteralAndJsonEscaped(result, passphraseToRedact, "[REDACTED]");
            if (!string.Equals(trimmed, passphraseToRedact, StringComparison.Ordinal))
            {
                result = RedactLiteralAndJsonEscaped(result, trimmed, "[REDACTED]");
            }
        }

        result = BearerTokenRegex().Replace(result, "Bearer [REDACTED]");

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            result = RedactLiteralAndJsonEscaped(result, userProfile, "[REDACTED_USER_PROFILE]", StringComparison.OrdinalIgnoreCase);
            result = RedactLiteralAndJsonEscaped(result, userProfile.Replace('\\', '/'), "[REDACTED_USER_PROFILE]", StringComparison.OrdinalIgnoreCase);
        }

        result = WindowsUserSegmentRegex().Replace(result, "${prefix}[REDACTED_USER]");
        return result;
    }

    private static string RedactLiteralAndJsonEscaped(
        string text,
        string secret,
        string replacement,
        StringComparison comparison = StringComparison.Ordinal)
    {
        var updated = text.Replace(secret, replacement, comparison);
        var doubleBackslash = secret.Replace("\\", "\\\\", StringComparison.Ordinal);
        if (!string.Equals(doubleBackslash, secret, comparison))
        {
            updated = updated.Replace(doubleBackslash, replacement, comparison);
        }

        var jsonEscaped = JsonEncodedText.Encode(secret).ToString();
        if (!string.Equals(jsonEscaped, secret, comparison))
        {
            updated = updated.Replace(jsonEscaped, replacement, comparison);
        }

        return updated;
    }

    [GeneratedRegex(@"Bearer\s+[^""\s]+", RegexOptions.IgnoreCase)]
    private static partial Regex BearerTokenRegex();

    [GeneratedRegex(@"(?<prefix>(?:/|\\{1,2})Users(?:/|\\{1,2}))[^/\\""\s]+", RegexOptions.IgnoreCase)]
    private static partial Regex WindowsUserSegmentRegex();
}
