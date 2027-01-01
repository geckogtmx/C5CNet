namespace C5CNet.Core.Config;

/// <summary>
/// Encrypted local storage abstraction for the Star Citizen telemetry passphrase (<c>ADR-014</c>).
/// </summary>
public interface IPassphraseStore
{
    bool HasPassphrase { get; }
    void Save(string passphrase);
    string? Load();
    void Clear();
}
