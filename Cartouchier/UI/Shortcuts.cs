namespace Cartouchier.UI;

/// <summary>Touches des 16 cartouches d'une page : 1 à 9, 0, puis A à F.</summary>
internal static class Shortcuts
{
    private const string Labels = "1234567890ABCDEF";

    public static string LabelFor(int cartIndex) => cartIndex is >= 0 and < 16 ? Labels[cartIndex].ToString() : "";

    /// <summary>
    /// Touche physique sans Ctrl/Alt -> index de cartouche. Marche aussi sur AZERTY : la touche « & » de la
    /// rangée du haut est la touche virtuelle D1, qu'on la presse avec ou sans Maj.
    /// </summary>
    public static bool TryGetCartIndex(Keys keyData, out int index)
    {
        index = -1;
        if ((keyData & (Keys.Control | Keys.Alt)) != 0) return false;

        switch (keyData & Keys.KeyCode)
        {
            case >= Keys.D1 and <= Keys.D9: index = (int)(keyData & Keys.KeyCode) - (int)Keys.D1; return true;
            case Keys.D0: index = 9; return true;
            case >= Keys.NumPad1 and <= Keys.NumPad9: index = (int)(keyData & Keys.KeyCode) - (int)Keys.NumPad1; return true;
            case Keys.NumPad0: index = 9; return true;
            case >= Keys.A and <= Keys.F: index = 10 + (int)(keyData & Keys.KeyCode) - (int)Keys.A; return true;
            default: return false;
        }
    }
}
