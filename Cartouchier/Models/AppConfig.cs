namespace Cartouchier.Models;

/// <summary>Contenu complet de config.json.</summary>
public sealed class AppConfig
{
    public static readonly string[] DefaultPageNames = { "Jingles", "Annonces", "Virgules", "Effets" };

    public int Version { get; set; } = 1;

    /// <summary>Volume général, 0 à 100.</summary>
    public int MasterVolume { get; set; } = 100;

    /// <summary>ID du périphérique WASAPI choisi ; null = sortie par défaut.</summary>
    public string? OutputDeviceId { get; set; }

    /// <summary>ID du périphérique de pré-écoute (PFL) ; null = aucune (jamais de repli sur la sortie par défaut).</summary>
    public string? PflDeviceId { get; set; }

    /// <summary>Option « Copier le fichier dans Sons » à l'assignation (cochée par défaut).</summary>
    public bool CopyToSounds { get; set; } = true;

    public List<Page> Pages { get; set; } = new();

    public static AppConfig CreateDefault()
    {
        var cfg = new AppConfig();
        foreach (var name in DefaultPageNames) cfg.Pages.Add(new Page(name));
        return cfg;
    }

    /// <summary>Rend la config utilisable quoi qu'il y ait dans le fichier (jamais d'exception).</summary>
    public void Normalize()
    {
        MasterVolume = Math.Clamp(MasterVolume, 0, 100);
        if (string.IsNullOrWhiteSpace(OutputDeviceId)) OutputDeviceId = null;
        if (string.IsNullOrWhiteSpace(PflDeviceId)) PflDeviceId = null;
        Pages ??= new List<Page>();
        Pages.RemoveAll(p => p is null);
        if (Pages.Count == 0)
            foreach (var name in DefaultPageNames) Pages.Add(new Page(name));
        foreach (var p in Pages) p.Normalize();
    }
}
