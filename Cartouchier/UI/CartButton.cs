using System.Drawing.Drawing2D;
using Cartouchier.Models;

namespace Cartouchier.UI;

/// <summary>
/// Bouton cartouche entièrement dessiné (double buffering) : titre, durée, touche de raccourci,
/// et pendant la lecture temps restant, barre de progression et clignotement rouge sur les 5 dernières secondes.
/// </summary>
public sealed class CartButton : Control
{
    private const double BlinkSeconds = 5.0;

    private const TextFormatFlags TitleFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
        | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
    private const TextFormatFlags LineFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
        | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

    private Cart? _cart;
    private bool _editMode = true;
    private bool _hover, _dropHover;

    // état de lecture affiché
    private bool _playing, _blink, _playingPfl;
    private bool _pflArmed;
    private double _fraction;
    private int _remainingSeconds, _barPixels;

    // polices (recalculées au redimensionnement / changement de titre)
    private Font? _titleFont, _timeFont, _bigTimeFont, _smallFont, _badgeFont;
    private int _fontsForHeight = -1;
    private string? _titleKey;

    public CartButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw, true);
        // Un double-clic rapide doit compter pour deux clics (démarrer puis arrêter), pas pour un double-clic.
        SetStyle(ControlStyles.Selectable | ControlStyles.StandardDoubleClick, false);
        TabStop = false;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
    }

    /// <summary>Clic gauche (déclenché à l'appui, pour réagir sans délai).</summary>
    public event Action<CartButton>? Activated;

    /// <summary>Fichier déposé sur le bouton (glisser-déposer).</summary>
    public event Action<CartButton, string>? FileDropped;

    /// <summary>Case PFL cochée : le prochain déclenchement joue sur la sortie pré-écoute.</summary>
    public event Action<CartButton>? PflToggled;

    public bool PflArmed
    {
        get => _pflArmed;
        set { if (_pflArmed == value) return; _pflArmed = value; Invalidate(); }
    }

    private Rectangle PflRect
    {
        get
        {
            int bh = (int)Math.Max(Height * 0.15f, 18), bw = (int)Math.Max(Height * 0.42f, 44);
            int pad = (int)Math.Max(5f, Height * 0.05f);
            return new Rectangle(Width - pad - bw, pad, bw, bh);
        }
    }

    public int Index { get; set; }
    public string ShortcutLabel { get; set; } = "";

    public Cart? Cart
    {
        get => _cart;
        set
        {
            _cart = value;
            _titleKey = null;
            SetPlayback(false, 0, TimeSpan.Zero);
            Invalidate();
        }
    }

    /// <summary>Hors mode Live : affiche l'aide sur les cartouches vides.</summary>
    public bool EditMode
    {
        get => _editMode;
        set { _editMode = value; Invalidate(); }
    }

    /// <summary>Redessine après modification de la cartouche (titre, couleur, durée, fichier manquant...).</summary>
    public void RefreshCart()
    {
        _titleKey = null;
        Invalidate();
    }

    public void SetPlayback(bool playing, double fraction, TimeSpan remaining, bool onPfl = false)
    {
        double rs = Math.Max(0, remaining.TotalSeconds);
        bool blink = playing && rs <= BlinkSeconds && ((int)(rs * 2) & 1) == 1;
        int seconds = (int)Math.Ceiling(rs);
        int bar = playing ? (int)(Math.Clamp(fraction, 0, 1) * Math.Max(1, Width)) : 0;

        if (playing == _playing && onPfl == _playingPfl && blink == _blink && seconds == _remainingSeconds && bar == _barPixels) return;

        _playing = playing;
        _playingPfl = playing && onPfl;
        _blink = blink;
        _fraction = Math.Clamp(fraction, 0, 1);
        _remainingSeconds = seconds;
        _barPixels = bar;
        Invalidate();
    }

    // ---------- souris / glisser-déposer ----------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (_cart is { IsEmpty: false } && PflRect.Contains(e.Location)) PflToggled?.Invoke(this);
        else Activated?.Invoke(this);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnDragEnter(DragEventArgs drgevent)
    {
        base.OnDragEnter(drgevent);
        bool ok = AllowDrop && drgevent.Data?.GetDataPresent(DataFormats.FileDrop) == true;
        drgevent.Effect = ok ? DragDropEffects.Copy : DragDropEffects.None;
        _dropHover = ok;
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs drgevent)
    {
        base.OnDragOver(drgevent);
        drgevent.Effect = AllowDrop && drgevent.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy : DragDropEffects.None;
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _dropHover = false;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs drgevent)
    {
        base.OnDragDrop(drgevent);
        _dropHover = false;
        Invalidate();
        if (!AllowDrop) return;
        if (drgevent.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
            FileDropped?.Invoke(this, files[0]);
    }

    // ---------- dessin ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            PaintCore(e);
        }
        catch (Exception ex)
        {
            // Une erreur de dessin ne doit jamais remonter (le dessin est rejoué à chaque tick).
            Services.Logger.ErrorOnce("paint-CartButton", "Erreur de dessin (CartButton)", ex);
        }
    }

    private void PaintCore(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Back);
        if (Width < 12 || Height < 12) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float w = Width, h = Height;
        bool empty = _cart is null || _cart.IsEmpty;
        bool missing = !empty && _cart!.IsMissing;

        Color back = empty ? Theme.EmptyCart
            : missing ? Theme.MissingCart
            : Theme.Palette[Math.Clamp(_cart!.ColorIndex, 0, Theme.Palette.Length - 1)].Color;
        if (_playing && _blink) back = Theme.Blink;
        else if (_hover && !empty && !missing && !_playing) back = Theme.Lighten(back, 0.12f);

        float pad = Math.Max(5f, h * 0.05f);
        var bounds = new RectangleF(1, 1, w - 3, h - 3);
        using (var path = Theme.RoundedRect(bounds, Math.Min(w, h) * 0.07f))
        {
            using (var fill = new SolidBrush(back)) g.FillPath(fill, path);
            if (_dropHover)
            {
                using var pen = new Pen(Color.Yellow, 4f);
                g.DrawPath(pen, path);
            }
            else if (_playing)
            {
                using var pen = new Pen(_playingPfl ? Color.Cyan : Color.White, 3f);
                g.DrawPath(pen, path);
            }
            else if (empty)
            {
                using var pen = new Pen(Color.FromArgb(60, 60, 60), 1f);
                g.DrawPath(pen, path);
            }
        }

        EnsureFonts((int)h);

        // zones
        float barH = Math.Max(6f, h * 0.07f);
        float barY = h - pad - barH;
        var badge = new Rectangle((int)pad, (int)pad, (int)Math.Max(h * 0.17f, 20), (int)Math.Max(h * 0.15f, 18));
        var titleZone = new Rectangle((int)pad, (int)(h * 0.19f), (int)(w - 2 * pad), (int)(h * 0.45f));
        var timeZone = new Rectangle((int)pad, (int)(h * 0.64f), (int)(w - 2 * pad), (int)Math.Max(8, barY - h * 0.64f - 2));

        Color textColor = missing ? Color.FromArgb(200, 200, 200) : empty ? Theme.Muted : Theme.Text;

        // badge de raccourci
        using (var badgePath = Theme.RoundedRect(badge, badge.Height * 0.3f))
        using (var badgeBrush = new SolidBrush(Color.FromArgb(empty ? 70 : 110, 0, 0, 0)))
            g.FillPath(badgeBrush, badgePath);
        TextRenderer.DrawText(g, ShortcutLabel, _badgeFont, badge, empty ? Theme.Muted : Color.White, LineFlags);

        if (!empty)
        {
            var pfl = PflRect;
            using var pflPath = Theme.RoundedRect(pfl, pfl.Height * 0.3f);
            using (var pflBrush = new SolidBrush(_pflArmed ? Color.Cyan : Color.FromArgb(110, 0, 0, 0))) g.FillPath(pflBrush, pflPath);
            TextRenderer.DrawText(g, "PFL", _badgeFont, pfl, _pflArmed ? Color.Black : Color.White, LineFlags);
        }

        if (empty)
        {
            if (_editMode)
                TextRenderer.DrawText(g, "Glisser un fichier ici\nou clic droit", _smallFont, titleZone, Color.FromArgb(120, 120, 120), TitleFlags);
            return;
        }

        // titre (police ajustée à la taille du bouton)
        string title = string.IsNullOrWhiteSpace(_cart!.Title) ? "(sans titre)" : _cart.Title;
        EnsureTitleFont(title, titleZone.Size, h);
        TextRenderer.DrawText(g, title, _titleFont, titleZone, textColor, back, TitleFlags);

        if (missing)
        {
            TextRenderer.DrawText(g, "Fichier introuvable", _smallFont, timeZone, Color.FromArgb(255, 205, 130), back, LineFlags);
            return;
        }

        if (_playing)
        {
            TextRenderer.DrawText(g, Theme.FormatTime(_remainingSeconds, roundUp: false), _bigTimeFont, timeZone, Color.White, back, LineFlags);

            var track = new RectangleF(pad, barY, w - 2 * pad, barH);
            using var trackPath = Theme.RoundedRect(track, barH / 2);
            using (var trackBrush = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillPath(trackBrush, trackPath);
            g.SetClip(trackPath);
            using (var barBrush = new SolidBrush(Color.White))
                g.FillRectangle(barBrush, track.X, track.Y, (float)(track.Width * _fraction), track.Height);
            g.ResetClip();
        }
        else
        {
            string duration = _cart.DurationSeconds > 0 ? Theme.FormatTime(_cart.DurationSeconds, roundUp: false) : "--:--";
            TextRenderer.DrawText(g, duration, _timeFont, timeZone, Color.FromArgb(230, 230, 230), back, LineFlags);
        }
    }

    private void EnsureFonts(int height)
    {
        if (height == _fontsForHeight && _timeFont is not null) return;
        _fontsForHeight = height;
        _timeFont?.Dispose(); _bigTimeFont?.Dispose(); _smallFont?.Dispose(); _badgeFont?.Dispose();
        _timeFont = Theme.Px(height * 0.16f);
        _bigTimeFont = Theme.Px(height * 0.22f);
        _smallFont = Theme.Px(Math.Max(11f, height * 0.11f));
        _badgeFont = Theme.Px(Math.Max(11f, height * 0.12f));
        _titleKey = null;
    }

    /// <summary>Plus grande police (gras) dont le titre, retourné à la ligne, tient dans la zone.</summary>
    private void EnsureTitleFont(string title, Size zone, float height)
    {
        string key = $"{title}|{zone.Width}x{zone.Height}";
        if (key == _titleKey && _titleFont is not null) return;
        _titleKey = key;
        _titleFont?.Dispose();

        const float minPx = 11f;
        var proposed = new Size(Math.Max(10, zone.Width), int.MaxValue);
        for (float px = Math.Max(minPx, height * 0.26f); px >= minPx; px -= 2f)
        {
            var candidate = Theme.Px(px);
            if (TextRenderer.MeasureText(title, candidate, proposed, TitleFlags | TextFormatFlags.WordBreak).Height <= zone.Height)
            {
                _titleFont = candidate;
                return;
            }
            candidate.Dispose();
        }
        _titleFont = Theme.Px(minPx);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont?.Dispose(); _timeFont?.Dispose(); _bigTimeFont?.Dispose(); _smallFont?.Dispose(); _badgeFont?.Dispose();
        }
        base.Dispose(disposing);
    }
}
