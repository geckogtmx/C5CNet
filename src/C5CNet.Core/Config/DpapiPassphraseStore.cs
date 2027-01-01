using System.Security.Cryptography;
using System.Text;

namespace C5CNet.Core.Config;

/// <summary>
/// Stores the Star Citizen telemetry passphrase encrypted at rest using Windows DPAPI
/// (<see cref="DataProtectionScope.CurrentUser"/>) per <c>ADR-014</c>.
/// </summary>
public sealed class DpapiPassphraseStore : IPassphraseStore
{
    public const int MaxPassphraseBytes = 128;
    private static readonly byte[] Entropy = Encoding.ASCII.GetBytes("C5CNet.Telemetry.Passphrase.v1");

    private readonly string _filePath;

    public DpapiPassphraseStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public bool HasPassphrase => File.Exists(_filePath);

    public void Save(string passphrase)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows DPAPI is only supported on Windows.");
        }

        var normalized = ValidateAndNormalize(passphrase);
        var plainBytes = Encoding.ASCII.GetBytes(normalized);
        try
        {
            var encrypted = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);

            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllBytes(tempPath, encrypted);
                File.Move(tempPath, _filePath, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
                throw;
            }
        }
        finally
        {
            Array.Clear(plainBytes);
        }
    }

    public string? Load()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows DPAPI is only supported on Windows.");
        }

        if (!File.Exists(_filePath))
        {
            return null;
        }

        var encrypted = File.ReadAllBytes(_filePath);
        var plainBytes = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.ASCII.GetString(plainBytes);
        }
        finally
        {
            Array.Clear(plainBytes);
        }
    }

    public void Clear()
    {
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }

    public override string ToString()
        => $"DpapiPassphraseStore(Configured={HasPassphrase})";

    private static string ValidateAndNormalize(string passphrase)
    {
        ArgumentNullException.ThrowIfNull(passphrase);

        var trimmed = passphrase.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("Passphrase cannot be empty or whitespace.", nameof(passphrase));
        }

        foreach (var ch in trimmed)
        {
            if (ch < 0x20 || ch > 0x7E)
            {
                throw new ArgumentException(
                    "Passphrase must contain only printable ASCII characters (0x20-0x7E).",
                    nameof(passphrase));
            }
        }

        if (Encoding.ASCII.GetByteCount(trimmed) > MaxPassphraseBytes)
        {
            throw new ArgumentException(
                $"Passphrase must not exceed {MaxPassphraseBytes} bytes.",
                nameof(passphrase));
        }

        return trimmed;
    }
}
