namespace Cartouchier.UI;

/// <summary>Petites boîtes de dialogue modales (nom, volume) au thème sombre.</summary>
internal static class Dialogs
{
    private static Form CreateForm(IWin32Window owner, string title, int clientWidth, int clientHeight)
    {
        var form = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            BackColor = Theme.Panel,
            ForeColor = Color.White,
            AutoScaleMode = AutoScaleMode.Dpi,
            ClientSize = new Size(clientWidth, clientHeight),
        };
        return form;
    }

    private static Button CreateButton(string text, DialogResult result, int x, int y)
    {
        var b = new Button
        {
            Text = text,
            DialogResult = result,
            FlatStyle = FlatStyle.Flat,
            BackColor = result == DialogResult.OK ? Theme.Accent : Color.FromArgb(70, 70, 70),
            ForeColor = Color.White,
            Font = Theme.Px(18),
            Size = new Size(130, 44),
            Location = new Point(x, y),
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    /// <summary>Demande un texte non vide. Retourne null si annulé.</summary>
    public static string? Prompt(IWin32Window owner, string title, string label, string initial)
    {
        using var form = CreateForm(owner, title, 520, 170);
        var lbl = new Label { Text = label, AutoSize = false, Location = new Point(16, 14), Size = new Size(488, 28), Font = Theme.Px(18, FontStyle.Regular) };
        var box = new TextBox
        {
            Text = initial,
            Location = new Point(16, 50),
            Size = new Size(488, 34),
            Font = Theme.Px(22, FontStyle.Regular),
            BackColor = Color.FromArgb(55, 55, 55),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        var ok = CreateButton("OK", DialogResult.OK, 244, 108);
        var cancel = CreateButton("Annuler", DialogResult.Cancel, 384, 108);
        form.Controls.AddRange(new Control[] { lbl, box, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        form.Shown += (_, _) => { box.Focus(); box.SelectAll(); };

        if (form.ShowDialog(owner) != DialogResult.OK) return null;
        var text = box.Text.Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>Choix d'un volume 0-100 avec aperçu en direct. Retourne null si annulé.</summary>
    public static int? AskVolume(IWin32Window owner, string title, int initial, Action<int> preview)
    {
        using var form = CreateForm(owner, title, 520, 170);
        var slider = new VolumeSlider
        {
            Caption = "VOLUME",
            BackColor = Theme.Panel,
            Location = new Point(16, 16),
            Size = new Size(488, 80),
            Value = initial,
        };
        slider.ValueChanged += (_, _) => preview(slider.Value);
        var ok = CreateButton("OK", DialogResult.OK, 244, 108);
        var cancel = CreateButton("Annuler", DialogResult.Cancel, 384, 108);
        form.Controls.AddRange(new Control[] { slider, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        if (form.ShowDialog(owner) != DialogResult.OK) { preview(initial); return null; }
        return slider.Value;
    }
}
