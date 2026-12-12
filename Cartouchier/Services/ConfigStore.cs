using System.Text.Json;
using Cartouchier.Models;

namespace Cartouchier.Services;

/// <summary>Lecture/écriture de config.json (portable, écriture atomique, copie .bak).</summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _path;
    private readonly string _backup;
    private readonly string _temp;
    private readonly string _corrupt;
    private readonly object _gate = new();

    public ConfigStore() : this(AppPaths.ConfigFile) { }

    public ConfigStore(string configPath)
    {
        _path = configPath;
        _backup = configPath + ".bak";
        _temp = configPath + ".tmp";
        _corrupt = configPath + ".corrupt";
    }

    /// <summary>Charge la config. Ne lève jamais : retombe sur .bak puis sur les valeurs par défaut.</summary>
    public AppConfig Load()
    {
        lock (_gate)
        {
            if (!File.Exists(_path) && !File.Exists(_backup))
                return AppConfig.CreateDefault();

            var cfg = TryRead(_path);
            if (cfg is not null) return cfg;

            Logger.Error("config.json illisible, tentative avec config.json.bak");
            try { if (File.Exists(_path)) File.Copy(_path, _corrupt, overwrite: true); } catch { /* sans gravité */ }

            cfg = TryRead(_backup);
            if (cfg is not null)
            {
                // On restaure la sauvegarde comme config courante, pour que le prochain
                // enregistrement ne recopie pas le fichier corrompu dans .bak.
                try { File.Copy(_backup, _path, overwrite: true); } catch (Exception ex) { Logger.Error("Restauration de config.json.bak impossible", ex); }
                return cfg;
            }

            Logger.Error("config.json.bak illisible aussi : configuration par défaut");
            return AppConfig.CreateDefault();
        }
    }

    /// <summary>Enregistre. Retourne false (et journalise) en cas d'échec, sans lever d'exception.</summary>
    public bool Save(AppConfig config)
    {
        lock (_gate)
        {
            try
            {
                var json = JsonSerializer.Serialize(config, Options);

                // 1. écriture complète dans un .tmp (flush disque)
                using (var fs = new FileStream(_temp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var sw = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
                {
                    sw.Write(json);
                    sw.Flush();
                    fs.Flush(true);
                }

                // 2. sauvegarde de la version précédente
                if (File.Exists(_path)) File.Copy(_path, _backup, overwrite: true);

                // 3. remplacement atomique (MoveFileEx REPLACE_EXISTING)
                File.Move(_temp, _path, overwrite: true);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("Échec de l'enregistrement de config.json", ex);
                return false;
            }
        }
    }

    private static AppConfig? TryRead(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), Options);
            if (cfg is null) return null;
            cfg.Normalize();
            return cfg;
        }
        catch (Exception ex)
        {
            Logger.Error($"Lecture de {Path.GetFileName(path)} impossible", ex);
            return null;
        }
    }
}
