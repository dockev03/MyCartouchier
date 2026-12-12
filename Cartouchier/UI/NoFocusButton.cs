namespace Cartouchier.UI;

/// <summary>Bouton qui ne prend jamais le focus clavier : Espace/Entrée ne peuvent pas le déclencher par erreur.</summary>
public sealed class NoFocusButton : Button
{
    public NoFocusButton()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }
}
