using System.Text.Json.Serialization;

namespace Cartouchier.Models;

/// <summary>Une cartouche (un bouton de la grille). Vide tant qu'aucun fichier n'est assigné.</summary>
public sealed class Cart
{
    public const int PaletteSize = 8;

    public string Title { get; set; } = "";

    /// <summary>Chemin tel que stocké dans config.json (relatif à l'exe si dans « Sons », absolu sinon).</summary>
    public string? FilePath { get; set; }

    /// <summary>Index dans la palette de 8 couleurs.</summary>
    public int ColorIndex { get; set; }

    /// <summary>Volume de la cartouche, 0 à 100.</summary>
    public int Volume { get; set; } = 100;

    /// <summary>Durée mémorisée à l'assignation (évite d'ouvrir 64 fichiers au démarrage).</summary>
    public double DurationSeconds { get; set; }

    [JsonIgnore]
    public bool IsEmpty => string.IsNullOrWhiteSpace(FilePath);

    /// <summary>Calculé à l'exécution : le fichier n'existe pas (ou plus).</summary>
    [JsonIgnore]
    public bool IsMissing { get; set; }

    public void Clear()
    {
        Title = "";
        FilePath = null;
        ColorIndex = 0;
        Volume = 100;
        DurationSeconds = 0;
        IsMissing = false;
    }

    /// <summary>Ramène les valeurs lues dans le JSON dans des bornes valides.</summary>
    public void Normalize()
    {
        Title ??= "";
        if (string.IsNullOrWhiteSpace(FilePath)) FilePath = null;
        ColorIndex = Math.Clamp(ColorIndex, 0, PaletteSize - 1);
        Volume = Math.Clamp(Volume, 0, 100);
        if (double.IsNaN(DurationSeconds) || DurationSeconds < 0) DurationSeconds = 0;
    }
}
