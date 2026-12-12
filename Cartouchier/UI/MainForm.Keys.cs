namespace Cartouchier.UI;

/// <summary>Raccourcis clavier, actifs quel que soit le contrôle qui a le focus.</summary>
public sealed partial class MainForm
{
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const long KeyAutoRepeatBit = 0x40000000; // bit 30 de lParam : la touche était déjà enfoncée

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (msg.Msg is WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            try
            {
                // Une touche maintenue enfoncée répète WM_KEYDOWN : sans ce filtre, un 1 maintenu
                // démarrerait/arrêterait la cartouche en boucle.
                bool isRepeat = (msg.LParam.ToInt64() & KeyAutoRepeatBit) != 0;
                if (HandleShortcut(keyData, isRepeat)) return true;
            }
            catch (Exception ex)
            {
                Services.Logger.Error("Raccourci clavier", ex);
                ShowMessage($"Erreur : {ex.Message}");
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Retourne true si la touche est un de nos raccourcis (même ignorée parce que répétée).</summary>
    private bool HandleShortcut(Keys keyData, bool isRepeat)
    {
        Keys key = keyData & Keys.KeyCode;
        Keys modifiers = keyData & Keys.Modifiers;

        if (keyData == Keys.Escape)
        {
            if (!isRepeat) StopAllCarts();
            return true;
        }

        if (keyData == (Keys.Control | Keys.L))
        {
            if (!isRepeat) ToggleLive();
            return true;
        }

        if (keyData == Keys.F11)
        {
            if (!isRepeat && !_live) ToggleFullscreen();
            return true;
        }

        if (modifiers == Keys.None && key is >= Keys.F1 and <= Keys.F8)
        {
            if (!isRepeat) SelectPage(key - Keys.F1);
            return true;
        }

        if (key == Keys.Tab && (modifiers == Keys.Control || modifiers == (Keys.Control | Keys.Shift)))
        {
            if (!isRepeat) CyclePage((modifiers & Keys.Shift) != 0 ? -1 : 1);
            return true;
        }

        if (Shortcuts.TryGetCartIndex(keyData, out int index))
        {
            if (!isRepeat && index < _grid.Buttons.Count) OnCartActivated(_grid.Buttons[index]);
            return true;
        }

        return false;
    }

    private void CyclePage(int direction)
    {
        int count = _config.Pages.Count;
        if (count <= 1) return;
        SelectPage((_pageIndex + direction + count) % count);
    }
}
