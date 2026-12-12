namespace Cartouchier.UI;

/// <summary>Thème sombre pour tous les menus (MenuStrip, ContextMenuStrip, sous-menus).</summary>
internal sealed class DarkColorTable : ProfessionalColorTable
{
    private static readonly Color Bg = Color.FromArgb(32, 32, 32);
    private static readonly Color Hot = Color.FromArgb(0, 92, 168);
    private static readonly Color Border = Color.FromArgb(80, 80, 80);

    public override Color ToolStripDropDownBackground => Bg;
    public override Color ImageMarginGradientBegin => Bg;
    public override Color ImageMarginGradientMiddle => Bg;
    public override Color ImageMarginGradientEnd => Bg;
    public override Color MenuBorder => Border;
    public override Color MenuItemBorder => Hot;
    public override Color MenuItemSelected => Hot;
    public override Color MenuItemSelectedGradientBegin => Hot;
    public override Color MenuItemSelectedGradientEnd => Hot;
    public override Color MenuItemPressedGradientBegin => Hot;
    public override Color MenuItemPressedGradientMiddle => Hot;
    public override Color MenuItemPressedGradientEnd => Hot;
    public override Color MenuStripGradientBegin => Theme.Panel;
    public override Color MenuStripGradientEnd => Theme.Panel;
    public override Color SeparatorDark => Border;
    public override Color SeparatorLight => Border;
    public override Color CheckBackground => Hot;
    public override Color CheckSelectedBackground => Hot;
    public override Color CheckPressedBackground => Hot;
    public override Color ButtonSelectedHighlight => Hot;
}

internal static class DarkMenu
{
    public static void Install()
    {
        ToolStripManager.Renderer = new ToolStripProfessionalRenderer(new DarkColorTable()) { RoundedEdges = false };
    }

    public static Font MenuFont { get; } = new(Theme.FontName, 13f, FontStyle.Regular, GraphicsUnit.Point);

    public static ToolStripMenuItem Item(string text, EventHandler? onClick = null)
    {
        var item = new ToolStripMenuItem(text) { ForeColor = Color.White, Font = MenuFont };
        if (onClick is not null) item.Click += onClick;
        return item;
    }

    public static ToolStripSeparator Separator() => new() { ForeColor = Color.White };

    public static void Style(ToolStrip strip)
    {
        strip.BackColor = Theme.Panel;
        strip.ForeColor = Color.White;
        strip.Font = MenuFont;
    }
}
