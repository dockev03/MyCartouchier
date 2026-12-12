using Cartouchier.Models;
using Cartouchier.Services;

namespace Cartouchier.UI;

/// <summary>Fenêtre principale : en-tête (nom/logo, volume général, STOP TOUT), bandeau d'alerte, onglets, grille 4 x 4.</summary>
public sealed partial class MainForm : Form
{
    private const int TimerMs = 50;
    private static readonly TimeSpan MessageDuration = TimeSpan.FromSeconds(10);

    private readonly AppConfig _config;
    private readonly ConfigStore _store;
    private readonly AudioEngine _engine = new();   // sortie On Air
    private readonly AudioEngine _pfl = new();      // sortie Pré-écoute
    private readonly HashSet<Cart> _pflArmed = new(); // cases PFL cochées (non sauvegardé, volontairement)
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = TimerMs };

    private readonly Panel _header = new();
    private readonly Label _brand = new();
    private readonly PictureBox _logoBox = new();
    private readonly Label _liveBadge = new();
    private readonly VolumeSlider _masterSlider = new();
    private readonly NoFocusButton _stopAll = new();
    private readonly Label _banner = new();
    private readonly PageTabs _tabs = new();
    private readonly CartGrid _grid = new();

    private int _pageIndex;
    private string? _outputLostText;
    private string? _transientText;
    private DateTime _transientUntil;

    public MainForm(AppConfig config, ConfigStore store)
    {
        _config = config;
        _store = store;

        Text = "Cartouchier - Vichy Radio";
        BackColor = Theme.Back;
        ForeColor = Theme.Text;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 600);
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        ClientSize = new Size(Math.Min(1280, area.Width - 40), Math.Min(800, area.Height - 80));
        WindowState = FormWindowState.Maximized; // PC portable : on démarre en grand

        BuildHeader();
        BuildBanner();

        _tabs.Height = S(56);
        _tabs.Dock = DockStyle.Top;
        _tabs.BackColor = Theme.Back;
        _tabs.PageSelected += SelectPage;
        _tabs.PageMenuRequested += OnPageMenuRequested;
        _tabs.AddRequested += AddPage;

        _grid.Dock = DockStyle.Fill;
        foreach (var button in _grid.Buttons)
        {
            button.Activated += OnCartActivated;
            button.FileDropped += OnFileDropped;
            button.PflToggled += OnPflToggled;
        }
        _banner.Click += (_, _) => ShowOutputPopup();

        // L'ordre d'ajout compte pour le docking : le contrôle Fill d'abord, puis les barres du bas vers le haut.
        Controls.Add(_grid);
        Controls.Add(_tabs);
        Controls.Add(_banner);
        Controls.Add(_header);
        BuildMenus();
        Controls.Add(_menu);
        LoadLogo();

        _engine.OutputLost += OnOutputLost;
        _engine.PlaybackFailed += OnPlaybackFailed;
        _pfl.OutputLost += reason => { Logger.Error($"Sortie pré-écoute perdue : {reason}"); ShowMessage("Sortie pré-écoute perdue : choisissez-la à nouveau (menu Sortie pré-écoute)."); };
        _pfl.PlaybackFailed += OnPlaybackFailed;
        _masterSlider.Value = _config.MasterVolume;
        _engine.MasterVolume = _config.MasterVolume;

        RefreshTabs();
        SelectPage(0);
        ApplyEditMode();

        _timer.Tick += OnTick;
        _timer.Start();
    }

    private int S(int pixels) => (int)Math.Round(pixels * DeviceDpi / 96.0);

    // ---------- construction de l'interface ----------

    private void BuildHeader()
    {
        _header.Height = S(84);
        _header.Dock = DockStyle.Top;
        _header.BackColor = Theme.Panel;

        _brand.Text = "Vichy Radio";
        _brand.ForeColor = Theme.Text;
        _brand.AutoSize = false;
        _brand.TextAlign = ContentAlignment.MiddleLeft;
        _brand.Font = Theme.Px(S(34));

        _masterSlider.Caption = "VOLUME GÉNÉRAL";
        _masterSlider.BackColor = Theme.Panel;
        _masterSlider.ValueChanged += (_, _) => _engine.MasterVolume = _masterSlider.Value;
        _masterSlider.ValueCommitted += (_, _) =>
        {
            _config.MasterVolume = _masterSlider.Value;
            SaveConfig();
        };

        _stopAll.Text = "STOP TOUT";
        _stopAll.Font = Theme.Px(S(30));
        _stopAll.FlatStyle = FlatStyle.Flat;
        _stopAll.FlatAppearance.BorderSize = 0;
        _stopAll.BackColor = Theme.Danger;
        _stopAll.ForeColor = Color.White;
        _stopAll.Cursor = Cursors.Hand;
        _stopAll.Click += (_, _) => StopAllCarts();

        _logoBox.SizeMode = PictureBoxSizeMode.Zoom;
        _logoBox.BackColor = Theme.Panel;
        _logoBox.Visible = false;

        _liveBadge.Text = "● LIVE";
        _liveBadge.AutoSize = false;
        _liveBadge.TextAlign = ContentAlignment.MiddleCenter;
        _liveBadge.Font = Theme.Px(S(26));
        _liveBadge.ForeColor = Color.White;
        _liveBadge.BackColor = Theme.Danger;
        _liveBadge.Visible = false;

        _header.Controls.Add(_brand);
        _header.Controls.Add(_logoBox);
        _header.Controls.Add(_liveBadge);
        _header.Controls.Add(_masterSlider);
        _header.Controls.Add(_stopAll);
        _header.Resize += (_, _) => LayoutHeader();
        LayoutHeader();
    }

    private void LayoutHeader()
    {
        int pad = S(10);
        int h = _header.Height - 2 * pad;
        int stopW = S(250);
        int sliderW = Math.Min(S(360), Math.Max(S(160), _header.Width / 3));

        _stopAll.SetBounds(_header.Width - pad - stopW, pad, stopW, h);
        _masterSlider.SetBounds(_stopAll.Left - pad * 2 - sliderW, pad, sliderW, h);

        int right = _masterSlider.Left - pad; // limite droite de la zone de gauche (logo / nom / badge Live)
        if (_liveBadge.Visible)
        {
            int badgeW = S(130);
            _liveBadge.SetBounds(right - badgeW, pad, badgeW, h);
            right = _liveBadge.Left - pad;
        }
        int leftW = Math.Max(10, right - pad);
        _brand.SetBounds(pad, pad, leftW, h);
        if (_logoBox.Image is { Height: > 0 } logo)
        {
            int logoW = Math.Min((int)(h * (double)logo.Width / logo.Height), leftW);
            _logoBox.SetBounds(pad, pad, Math.Max(10, logoW), h);
        }
    }

    private void BuildBanner()
    {
        _banner.Height = S(44);
        _banner.Dock = DockStyle.Top;
        _banner.Visible = false;
        _banner.TextAlign = ContentAlignment.MiddleCenter;
        _banner.ForeColor = Color.White;
        _banner.BackColor = Theme.Danger;
        _banner.Font = Theme.Px(S(20));
        _banner.Cursor = Cursors.Hand;
        _banner.AutoEllipsis = true;
    }

    // ---------- pages ----------

    private Page CurrentPage => _config.Pages[_pageIndex];

    private void RefreshTabs() => _tabs.SetPages(_config.Pages.Select(p => p.Name), _pageIndex);

    private void SelectPage(int index)
    {
        if (index < 0 || index >= _config.Pages.Count) return;
        _pageIndex = index;
        foreach (var cart in CurrentPage.Carts) UpdateMissing(cart);
        _grid.Bind(CurrentPage);
        SyncPflFlags();
        _tabs.SelectedIndex = index;
    }

    private static void UpdateMissing(Cart cart)
    {
        if (cart.IsEmpty) { cart.IsMissing = false; return; }
        try { cart.IsMissing = !File.Exists(AppPaths.Resolve(cart.FilePath!)); }
        catch { cart.IsMissing = true; } // chemin invalide
    }

    // ---------- lecture ----------

    private void OnCartActivated(CartButton button)
    {
        var cart = button.Cart;
        if (cart is null || cart.IsEmpty) return;
        try
        {
            ToggleCart(cart);
        }
        catch (Exception ex)
        {
            Logger.Error("Déclenchement d'une cartouche", ex);
            ShowMessage($"Erreur : {ex.Message}");
        }
    }

    /// <summary>Clic / raccourci : lecture depuis le début, ou arrêt de CETTE cartouche si elle joue déjà.</summary>
    private void ToggleCart(Cart cart)
    {
        if (_engine.IsPlaying(cart) || _pfl.IsPlaying(cart))
        {
            StopCart(cart);
            return;
        }

        UpdateMissing(cart);
        if (cart.IsMissing)
        {
            RefreshButton(cart);
            ShowMessage($"Fichier introuvable : {cart.Title}");
            return;
        }

        bool toPfl = _pflArmed.Contains(cart);
        if (toPfl && !_pfl.OutputAvailable)
        {
            ShowMessage("Pré-écoute : aucune sortie configurée (menu Sortie pré-écoute).");
            return;
        }
        var engine = toPfl ? _pfl : _engine;
        string? error = engine.Play(cart, AppPaths.Resolve(cart.FilePath!));
        if (error is not null)
        {
            ShowMessage(error);
            return;
        }

        // la durée mémorisée peut être périmée si le fichier a été remplacé : on la corrige
        if (engine.TryGetProgress(cart, out var p) && Math.Abs(p.Total.TotalSeconds - cart.DurationSeconds) > 0.5)
        {
            cart.DurationSeconds = p.Total.TotalSeconds;
            SaveConfig();
        }
    }

    private void StopAllCarts()
    {
        _engine.StopAll();
        _pfl.StopAll();
    }

    private void StopCart(Cart cart)
    {
        _engine.Stop(cart);
        _pfl.Stop(cart);
    }

    private void OnPflToggled(CartButton button)
    {
        var cart = button.Cart;
        if (cart is null || cart.IsEmpty) return;
        if (!_pflArmed.Add(cart)) _pflArmed.Remove(cart);
        button.PflArmed = _pflArmed.Contains(cart);
    }

    private void SyncPflFlags()
    {
        foreach (var b in _grid.Buttons) b.PflArmed = b.Cart is not null && _pflArmed.Contains(b.Cart);
    }

    private void RefreshButton(Cart cart)
    {
        foreach (var b in _grid.Buttons)
            if (ReferenceEquals(b.Cart, cart)) b.RefreshCart();
    }

    // ---------- événements du moteur audio ----------

    private void OnOutputLost(string reason)
    {
        _outputLostText = "SORTIE AUDIO PERDUE - cliquez ici pour choisir une sortie";
        Logger.Error($"Sortie audio perdue : {reason}");
    }

    private void OnPlaybackFailed(Cart cart, string error)
        => ShowMessage($"Lecture interrompue : {(string.IsNullOrWhiteSpace(cart.Title) ? "cartouche" : cart.Title)} ({error})");

    // ---------- bandeau ----------

    /// <summary>Message non bloquant dans le bandeau (disparaît seul après quelques secondes).</summary>
    public void ShowMessage(string text)
    {
        _transientText = text;
        _transientUntil = DateTime.UtcNow + MessageDuration;
        UpdateBanner();
    }

    private void UpdateBanner()
    {
        string? text = _outputLostText;
        Color color = Theme.Danger;
        if (text is null && _transientText is not null)
        {
            if (DateTime.UtcNow > _transientUntil) _transientText = null;
            else { text = _transientText; color = Theme.Warning; }
        }

        if (text is null)
        {
            if (_banner.Visible) _banner.Visible = false;
            return;
        }
        if (_banner.Text != text) _banner.Text = text;
        if (_banner.BackColor != color) _banner.BackColor = color;
        if (!_banner.Visible) _banner.Visible = true;
    }

    // ---------- timer UI (~50 ms) ----------

    private void OnTick(object? sender, EventArgs e)
    {
        try
        {
            _engine.Poll();
            _pfl.Poll();
            foreach (var b in _grid.Buttons)
            {
                var cart = b.Cart;
                if (cart is not null && _engine.TryGetProgress(cart, out var p))
                    b.SetPlayback(true, p.Fraction, p.Remaining);
                else if (cart is not null && _pfl.TryGetProgress(cart, out var q))
                    b.SetPlayback(true, q.Fraction, q.Remaining, onPfl: true);
                else
                    b.SetPlayback(false, 0, TimeSpan.Zero);
            }
            UpdateBanner();
        }
        catch (Exception ex)
        {
            Logger.Error("Erreur dans le timer d'interface", ex);
        }
    }

    // ---------- démarrage / fermeture ----------

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        OpenAudioOutput(_config.OutputDeviceId);
        if (_config.PflDeviceId is not null && !_pfl.OpenOutput(_config.PflDeviceId, allowDefaultFallback: false).Ok)
            ShowMessage("La sortie pré-écoute mémorisée est absente : choisissez-la dans le menu Sortie pré-écoute.");
    }

    /// <summary>Ouvre la sortie audio (celle mémorisée, sinon la sortie par défaut) et signale tout problème dans le bandeau.</summary>
    private void OpenAudioOutput(string? deviceId)
    {
        var result = _engine.OpenOutput(deviceId);
        if (!result.Ok)
        {
            _outputLostText = "AUCUNE SORTIE AUDIO - cliquez ici pour en choisir une";
            Logger.Error($"Aucune sortie audio disponible : {result.Error}");
        }
        else
        {
            _outputLostText = null;
            if (result.FellBackToDefault)
                ShowMessage("La sortie audio mémorisée est absente : sortie par défaut de Windows utilisée.");
        }
        UpdateBanner();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) return;
        // Ne jamais bloquer l'arrêt de Windows
        if (e.CloseReason is CloseReason.WindowsShutDown or CloseReason.TaskManagerClosing) return;

        int playing = _engine.PlayingCount + _pfl.PlayingCount;
        if (playing == 0 && !_live) return;

        string text = playing > 0
            ? $"{playing} cartouche(s) en cours de lecture.\n\nQuitter quand même ?"
            : "Le mode Live est actif.\n\nQuitter l'application ?";
        var answer = MessageBox.Show(this, text, "Quitter le cartouchier",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) e.Cancel = true;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _engine.Dispose();
        _pfl.Dispose();
        foreach (var image in _menuImages) image.Dispose();
        base.OnFormClosed(e);
    }

    private void SaveConfig()
    {
        if (!_store.Save(_config))
            ShowMessage("Impossible d'enregistrer config.json (clé USB pleine ou protégée en écriture ?)");
    }
}
