namespace Cartouchier.Services;

/// <summary>Tous les chemins sont relatifs au dossier de l'exe (mode portable, clé USB).</summary>
public static class AppPaths
{
    public static string BaseDir { get; } = ComputeBaseDir();
    public static string ConfigFile => Path.Combine(BaseDir, "config.json");
    public static string ConfigBackup => ConfigFile + ".bak";
    public static string ConfigTemp => ConfigFile + ".tmp";
    public static string ConfigCorrupt => ConfigFile + ".corrupt";
    public static string LogFile => Path.Combine(BaseDir, "cartouchier.log");
    public static string LogoFile => Path.Combine(BaseDir, "logo.png");
    public static string SoundsDir => Path.Combine(BaseDir, "Sons");

    private static string ComputeBaseDir()
    {
        // En exe monofichier, AppContext.BaseDirectory peut pointer vers un dossier d'extraction :
        // on s'appuie sur le chemin réel de l'exe. Sous « dotnet run », ProcessPath est dotnet.exe.
        var exe = Environment.ProcessPath;
        var name = Path.GetFileNameWithoutExtension(exe);
        if (!string.IsNullOrEmpty(exe) && !string.Equals(name, "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            var dir = Path.GetDirectoryName(exe);
            if (!string.IsNullOrEmpty(dir)) return dir;
        }
        return AppContext.BaseDirectory;
    }

    /// <summary>Chemin stocké → chemin absolu utilisable.</summary>
    public static string Resolve(string storedPath)
        => Path.GetFullPath(Path.IsPathRooted(storedPath) ? storedPath : Path.Combine(BaseDir, storedPath));

    /// <summary>Chemin absolu → chemin à stocker : relatif si dans « Sons », absolu sinon.</summary>
    public static string ToStored(string absolutePath)
    {
        var full = Path.GetFullPath(absolutePath);
        return IsInSounds(full) ? Path.GetRelativePath(BaseDir, full) : full;
    }

    public static bool IsInSounds(string absolutePath)
    {
        var sounds = Path.GetFullPath(SoundsDir);
        if (!sounds.EndsWith(Path.DirectorySeparatorChar)) sounds += Path.DirectorySeparatorChar;
        return Path.GetFullPath(absolutePath).StartsWith(sounds, StringComparison.OrdinalIgnoreCase);
    }
}
