using Cartouchier.Services;
using Cartouchier.UI;

namespace Cartouchier;

internal static class Program
{
    private static MainForm? _mainForm;
    private static DateTime _lastMessage = DateTime.MinValue;

    [STAThread]
    private static void Main()
    {
        // Une exception dans un gestionnaire d'événement de l'interface ne doit pas fermer l'application.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => OnUiThreadException(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Logger.Error($"Exception non gérée (arrêt du processus : {e.IsTerminating})", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Logger.Error("Exception de tâche non observée", e.Exception);
            e.SetObserved();
        };

        try
        {
            ApplicationConfiguration.Initialize();
            DarkMenu.Install();

            var store = new ConfigStore();
            var config = store.Load();
            _mainForm = new MainForm(config, store);
            Application.Run(_mainForm);
        }
        catch (Exception ex)
        {
            Logger.Error("Erreur fatale", ex);
            MessageBox.Show(
                "Le cartouchier a rencontré une erreur et doit se fermer.\n\nDétails dans cartouchier.log (à côté de l'exécutable).\n\n" + ex.Message,
                "Cartouchier - Vichy Radio", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Journalise et affiche un message NON bloquant dans le bandeau ; l'application continue.</summary>
    private static void OnUiThreadException(Exception ex)
    {
        Logger.Error("Exception non gérée dans l'interface", ex);
        try
        {
            // anti-rafale : une même erreur répétée par le timer ne doit pas saturer le bandeau
            if (DateTime.UtcNow - _lastMessage < TimeSpan.FromSeconds(2)) return;
            _lastMessage = DateTime.UtcNow;
            _mainForm?.ShowMessage("Erreur interne (détails dans cartouchier.log) : " + ex.Message);
        }
        catch
        {
            // rien de plus à faire
        }
    }
}
