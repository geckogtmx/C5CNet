using C5CNet.Core.Config;
using C5CNet.Host.Shell;

namespace C5CNet.Host;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "C5CNet");
        var settingsStore = new SettingsStore(Path.Combine(appDataDir, "settings.json"));

        using var mainForm = new MainForm(settingsStore);
        Application.Run(mainForm);
    }
}
