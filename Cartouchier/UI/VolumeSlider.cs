using System.Drawing.Drawing2D;

namespace Cartouchier.UI;

/// <summary>Curseur de volume 0-100 dessiné à la main : grande cible à la souris, lisible en plein jour.</summary>
public sealed class VolumeSlider : Control
{
    private int _value = 100;
    private bool _dragging;
    private Font? _font;

    public VolumeSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
    }

    public string Caption { get; set; } = "VOLUME";

    public int Value
    {
        get => _value;
        set
        {
            value = Math.Clamp(value, 0, 100);
            if (value == _value) return;
            _value = value;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Valeur modifiée (peut être levée en rafale pendant le glissement).</summary>
    public event EventHandler? ValueChanged;

    /// <summary>Fin d'une action de l'utilisateur (relâchement de la souris, molette) : moment pour enregistrer.</summary>
    public event EventHandler? ValueCommitted;

    private RectangleF Track => new(Height * 0.45f, Height * 0.58f, Math.Max(10, Width - Height * 0.9f), Math.Max(8f, Height * 0.2f));

    private void SetFromX(int x)
    {
        var t = Track;
        Value = (int)Math.Round((x - t.Left) / t.Width * 100.0);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        Capture = true;
        SetFromX(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging) SetFromX(e.X);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_dragging) return;
        _dragging = false;
        Capture = false;
        ValueCommitted?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value += e.Delta > 0 ? 5 : -5;
        ValueCommitted?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            PaintCore(e);
        }
        catch (Exception ex)
        {
            // Une erreur de dessin ne doit jamais remonter (le dessin est rejoué à chaque tick).
            Services.Logger.ErrorOnce("paint-VolumeSlider", "Erreur de dessin (VolumeSlider)", ex);
        }
    }

    private void PaintCore(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Panel);
        if (Width < 40 || Height < 20) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_font is null || Math.Abs(_font.Size - Height * 0.30f) > 0.5f)
        {
            _font?.Dispose();
            _font = Theme.Px(Height * 0.30f);
        }

        var t = Track;
        float fillW = t.Width * _value / 100f;
        using (var trackPath = Theme.RoundedRect(t, t.Height / 2))
        using (var trackBrush = new SolidBrush(Color.FromArgb(70, 70, 70)))
            g.FillPath(trackBrush, trackPath);
        using (var fillPath = Theme.RoundedRect(new RectangleF(t.Left, t.Top, Math.Max(t.Height, fillW), t.Height), t.Height / 2))
        using (var fillBrush = new SolidBrush(Theme.Accent))
            g.FillPath(fillBrush, fillPath);

        float d = Height * 0.42f;
        using (var thumb = new SolidBrush(Color.White))
            g.FillEllipse(thumb, t.Left + fillW - d / 2, t.Top + t.Height / 2 - d / 2, d, d);

        var textRect = new Rectangle(0, 0, Width, (int)(Height * 0.5f));
        TextRenderer.DrawText(g, $"{Caption}  {_value} %", _font, textRect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _font?.Dispose();
        base.Dispose(disposing);
    }
}
