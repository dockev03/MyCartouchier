using Cartouchier.Services;
using Cartouchier.UI;

namespace Cartouchier;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        DarkMenu.Install();

        var store = new ConfigStore();
        var config = store.Load();

        Application.Run(new MainForm(config, store));
    }
}
