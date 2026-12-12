namespace Cartouchier.UI;

/// <summary>Petites boîtes de dialogue modales (nom, volume) au thème sombre, dimensionnées selon le DPI.</summary>
internal static class Dialogs
{
    private static Form CreateForm(string title, int clientWidth, int clientHeight, out Func<int, int> scale)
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
        };
        var f = form;
        scale = px => (int)Math.Round(px * f.DeviceDpi / 96.0);
        form.ClientSize = new Size(scale(clientWidth), scale(clientHeight));
        return form;
    }

    private static Button CreateButton(string text, DialogResult result, Rectangle bounds, Func<int, int> s)
    {
        var b = new Button
        {
            Text = text,
            DialogResult = result,
            FlatStyle = FlatStyle.Flat,
            BackColor = result == DialogResult.OK ? Theme.Accent : Color.FromArgb(70, 70, 70),
            ForeColor = Color.White,
            Font = Theme.Px(s(18)),
            Bounds = bounds,
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Rectangle R(Func<int, int> s, int x, int y, int w, int h) => new(s(x), s(y), s(w), s(h));

    /// <summary>Demande un texte non vide. Retourne null si annulé.</summary>
    public static string? Prompt(IWin32Window owner, string title, string label, string initial)
    {
        using var form = CreateForm(title, 520, 170, out var s);
        var lbl = new Label { Text = label, AutoSize = false, Bounds = R(s, 16, 14, 488, 28), Font = Theme.Px(s(18), FontStyle.Regular) };
        var box = new TextBox
        {
            Text = initial,
            Bounds = R(s, 16, 50, 488, 34),
            Font = Theme.Px(s(22), FontStyle.Regular),
            BackColor = Color.FromArgb(55, 55, 55),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        var ok = CreateButton("OK", DialogResult.OK, R(s, 244, 108, 130, 44), s);
        var cancel = CreateButton("Annuler", DialogResult.Cancel, R(s, 384, 108, 120, 44), s);
        form.Controls.AddRange(new Control[] { lbl, box, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        form.Shown += (_, _) => { box.Focus(); box.SelectAll(); };

        if (form.ShowDialog(owner) != DialogResult.OK) return null;
        var text = box.Text.Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>Choix d'un volume 0-100 avec aperçu en direct. Retourne null si annulé (l'aperçu est alors annulé).</summary>
    public static int? AskVolume(IWin32Window owner, string title, int initial, Action<int> preview)
    {
        using var form = CreateForm(title, 520, 170, out var s);
        var slider = new VolumeSlider
        {
            Caption = "VOLUME",
            BackColor = Theme.Panel,
            Bounds = R(s, 16, 16, 488, 80),
            Value = initial,
        };
        slider.ValueChanged += (_, _) => preview(slider.Value);
        var ok = CreateButton("OK", DialogResult.OK, R(s, 244, 108, 130, 44), s);
        var cancel = CreateButton("Annuler", DialogResult.Cancel, R(s, 384, 108, 120, 44), s);
        form.Controls.AddRange(new Control[] { slider, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        if (form.ShowDialog(owner) != DialogResult.OK)
        {
            preview(initial);
            return null;
        }
        return slider.Value;
    }
}
