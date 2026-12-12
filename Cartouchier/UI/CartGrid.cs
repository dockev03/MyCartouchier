using Cartouchier.Models;

namespace Cartouchier.UI;

/// <summary>Grille 4 x 4 de boutons, redimensionnée avec la fenêtre. Les 16 boutons sont réutilisés à chaque changement de page.</summary>
public sealed class CartGrid : Panel
{
    private readonly CartButton[] _buttons = new CartButton[Page.CartCount];

    public CartGrid()
    {
        DoubleBuffered = true;
        BackColor = Theme.Back;
        // Tous les boutons sont créés AVANT d'être ajoutés : Controls.Add déclenche OnLayout.
        for (int i = 0; i < _buttons.Length; i++)
            _buttons[i] = new CartButton { Index = i, ShortcutLabel = Shortcuts.LabelFor(i) };
        Controls.AddRange(_buttons);
    }

    public IReadOnlyList<CartButton> Buttons => _buttons;

    public void Bind(Page page)
    {
        SuspendLayout();
        for (int i = 0; i < _buttons.Length; i++) _buttons[i].Cart = page.Carts[i];
        ResumeLayout();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_buttons.Any(b => b is null)) return; // construction en cours
        int gap = Math.Max(4, (int)(8 * DeviceDpi / 96f));
        int cellW = Math.Max(10, (ClientSize.Width - gap * (Page.Columns + 1)) / Page.Columns);
        int cellH = Math.Max(10, (ClientSize.Height - gap * (Page.Rows + 1)) / Page.Rows);
        // le reste de la division est réparti de chaque côté pour centrer la grille
        int offX = (ClientSize.Width - (cellW * Page.Columns + gap * (Page.Columns + 1))) / 2;
        int offY = (ClientSize.Height - (cellH * Page.Rows + gap * (Page.Rows + 1))) / 2;

        for (int i = 0; i < _buttons.Length; i++)
        {
            int row = i / Page.Columns, col = i % Page.Columns;
            _buttons[i].SetBounds(offX + gap + col * (cellW + gap), offY + gap + row * (cellH + gap), cellW, cellH);
        }
    }
}
