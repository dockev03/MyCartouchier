using System.Drawing.Drawing2D;

namespace Cartouchier.UI;

/// <summary>Couleurs et polices du thème sombre (lisible en plein jour : fort contraste, gros textes).</summary>
internal static class Theme
{
    public const string FontName = "Segoe UI";

    public static readonly Color Back = Color.FromArgb(16, 16, 16);
    public static readonly Color Panel = Color.FromArgb(30, 30, 30);
    public static readonly Color Text = Color.White;
    public static readonly Color Muted = Color.FromArgb(175, 175, 175);
    public static readonly Color Accent = Color.FromArgb(0, 120, 215);
    public static readonly Color Danger = Color.FromArgb(200, 30, 30);
    public static readonly Color Warning = Color.FromArgb(190, 95, 0);
    public static readonly Color Blink = Color.FromArgb(255, 40, 40);
    public static readonly Color EmptyCart = Color.FromArgb(34, 34, 34);
    public static readonly Color MissingCart = Color.FromArgb(66, 66, 66);

    /// <summary>8 couleurs contrastées, toutes lisibles avec du texte blanc (pas de rouge : réservé au clignotement).</summary>
    public static readonly (string Name, Color Color)[] Palette =
    {
        ("Bleu",     Color.FromArgb(0, 102, 204)),
        ("Vert",     Color.FromArgb(0, 128, 64)),
        ("Orange",   Color.FromArgb(192, 86, 0)),
        ("Violet",   Color.FromArgb(123, 63, 191)),
        ("Sarcelle", Color.FromArgb(0, 125, 125)),
        ("Magenta",  Color.FromArgb(194, 24, 105)),
        ("Ardoise",  Color.FromArgb(84, 98, 112)),
        ("Ocre",     Color.FromArgb(150, 110, 0)),
    };

    public static Font Px(float pixels, FontStyle style = FontStyle.Bold)
        => new(FontName, Math.Max(1f, pixels), style, GraphicsUnit.Pixel);

    public static Color Lighten(Color c, float amount)
        => Color.FromArgb(c.A,
            c.R + (int)((255 - c.R) * amount),
            c.G + (int)((255 - c.G) * amount),
            c.B + (int)((255 - c.B) * amount));

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Max(0.01f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseAllFigures();
        return path;
    }

    /// <summary>m:ss (ou h:mm:ss).</summary>
    public static string FormatTime(double seconds, bool roundUp)
    {
        int s = roundUp ? (int)Math.Ceiling(seconds) : (int)Math.Round(seconds);
        if (s < 0) s = 0;
        return s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }
}
