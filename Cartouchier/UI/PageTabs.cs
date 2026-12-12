namespace Cartouchier.UI;

/// <summary>Gros onglets de pages, dessinés à la main (F1 à F8 sélectionnent les 8 premiers).</summary>
public sealed class PageTabs : Control
{
    private readonly List<string> _names = new();
    private readonly List<Rectangle> _rects = new();
    private Rectangle _addRect;
    private int _selected;
    private bool _showAdd;
    private Font? _font, _hintFont;
    private int _fontHeight = -1;

    public PageTabs()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        DoubleBuffered = true;
    }

    public event Action<int>? PageSelected;
    public event Action<int, Point>? PageMenuRequested;
    public event Action? AddRequested;

    public int SelectedIndex
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    /// <summary>Affiche le bouton « + » (édition uniquement, pas en mode Live).</summary>
    public bool ShowAddButton
    {
        get => _showAdd;
        set { _showAdd = value; ComputeLayout(); Invalidate(); }
    }

    public void SetPages(IEnumerable<string> names, int selected)
    {
        _names.Clear();
        _names.AddRange(names);
        _selected = selected;
        ComputeLayout();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ComputeLayout();
    }

    private void EnsureFonts()
    {
        if (_fontHeight == Height && _font is not null) return;
        _fontHeight = Height;
        _font?.Dispose(); _hintFont?.Dispose();
        _font = Theme.Px(Height * 0.40f);
        _hintFont = Theme.Px(Math.Max(10f, Height * 0.22f), FontStyle.Regular);
    }

    private void ComputeLayout()
    {
        _rects.Clear();
        _addRect = Rectangle.Empty;
        if (Width < 20 || Height < 10) return;
        EnsureFonts();

        int gap = Math.Max(3, Height / 14);
        int addW = _showAdd ? Height + gap : 0;
        int padX = (int)(Height * 0.5f);

        var natural = _names.Select(n => TextRenderer.MeasureText(n, _font, new Size(int.MaxValue, Height),
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width + 2 * padX).ToList();
        int available = Width - addW - gap;
        int total = natural.Sum() + gap * Math.Max(0, natural.Count - 1);
        double scale = total > available && total > 0 ? (double)(available - gap * Math.Max(0, natural.Count - 1)) / natural.Sum() : 1.0;
        scale = Math.Max(0.1, scale);

        int x = 0;
        foreach (int w in natural)
        {
            int width = (int)(w * scale);
            _rects.Add(new Rectangle(x, 0, width, Height));
            x += width + gap;
        }
        if (_showAdd) _addRect = new Rectangle(x, 0, Height, Height);
    }

    private int HitTest(Point p)
    {
        for (int i = 0; i < _rects.Count; i++)
            if (_rects[i].Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int hit = HitTest(e.Location);
        if (e.Button == MouseButtons.Left)
        {
            if (hit >= 0) PageSelected?.Invoke(hit);
            else if (_showAdd && _addRect.Contains(e.Location)) AddRequested?.Invoke();
        }
        else if (e.Button == MouseButtons.Right && hit >= 0)
        {
            PageMenuRequested?.Invoke(hit, e.Location);
        }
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
            Services.Logger.ErrorOnce("paint-PageTabs", "Erreur de dessin (PageTabs)", ex);
        }
    }

    private void PaintCore(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Back);
        if (_font is null) ComputeLayout();
        if (_font is null) return;

        for (int i = 0; i < _rects.Count && i < _names.Count; i++)
        {
            bool selected = i == _selected;
            Color back = selected ? Theme.Accent : Theme.Panel;
            using (var brush = new SolidBrush(back)) g.FillRectangle(brush, _rects[i]);

            var textRect = Rectangle.Inflate(_rects[i], -6, 0);
            TextRenderer.DrawText(g, _names[i], _font, textRect, selected ? Color.White : Color.FromArgb(200, 200, 200), back,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (i < 8)
            {
                var hint = new Rectangle(_rects[i].Left + 6, _rects[i].Top + 2, _rects[i].Width - 12, (int)(Height * 0.3f));
                TextRenderer.DrawText(g, $"F{i + 1}", _hintFont, hint, selected ? Color.FromArgb(210, 230, 250) : Theme.Muted, back,
                    TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }

        if (_showAdd && !_addRect.IsEmpty)
        {
            using (var brush = new SolidBrush(Theme.Panel)) g.FillRectangle(brush, _addRect);
            TextRenderer.DrawText(g, "+", _font, _addRect, Color.White, Theme.Panel,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _font?.Dispose(); _hintFont?.Dispose(); }
        base.Dispose(disposing);
    }
}
