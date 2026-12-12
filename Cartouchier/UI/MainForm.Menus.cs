using Cartouchier.Models;
using Cartouchier.Services;

namespace Cartouchier.UI;

/// <summary>Barre de menus, menu clic droit des cartouches, menu des onglets, choix de la sortie audio.</summary>
public sealed partial class MainForm
{
    private readonly MenuStrip _menu = new();
    private readonly ContextMenuStrip _cartMenu = new();
    private readonly ContextMenuStrip _pageMenu = new();
    private readonly ContextMenuStrip _outputPopup = new();
    private readonly List<Image> _menuImages = new();

    private ToolStripMenuItem _optionCopyToSounds = null!;
    private ToolStripMenuItem _cartCopyToSounds = null!;
    private ToolStripMenuItem _cartRename = null!;
    private ToolStripMenuItem _cartColor = null!;
    private ToolStripMenuItem _cartVolume = null!;
    private ToolStripMenuItem _cartClear = null!;
    private ToolStripMenuItem _pageDelete = null!;

    private CartButton? _menuButton;
    private int _menuPageIndex;

    private void BuildMenus()
    {
        // --- barre de menus ---
        DarkMenu.Style(_menu);
        _menu.Dock = DockStyle.Top;

        var audio = DarkMenu.Item("Sortie On Air");
        audio.DropDownItems.Add(DarkMenu.Item("...")); // l'ouverture déclenche le remplissage réel
        audio.DropDownOpening += (_, _) => PopulateOutputMenu(audio.DropDownItems);

        _optionCopyToSounds = DarkMenu.Item("Copier les fichiers dans « Sons » à l'assignation", (_, _) => ToggleCopyToSounds());
        _optionCopyToSounds.CheckOnClick = false;
        var options = DarkMenu.Item("Options");
        options.DropDownItems.Add(_optionCopyToSounds);
        options.DropDownOpening += (_, _) => _optionCopyToSounds.Checked = _config.CopyToSounds;

        var pflMenu = DarkMenu.Item("Sortie pré-écoute");
        pflMenu.DropDownItems.Add(DarkMenu.Item("..."));
        pflMenu.DropDownOpening += (_, _) => PopulatePflMenu(pflMenu.DropDownItems);

        _menu.Items.Add(audio);
        _menu.Items.Add(pflMenu);
        _menu.Items.Add(options);
        BuildExtraMenus(_menu, options);

        // --- menu clic droit d'une cartouche ---
        DarkMenu.Style(_cartMenu);
        var choose = DarkMenu.Item("Choisir un fichier...", (_, _) => ChooseFileForMenuCart());
        _cartRename = DarkMenu.Item("Renommer...", (_, _) => RenameMenuCart());
        _cartColor = DarkMenu.Item("Couleur");
        for (int i = 0; i < Theme.Palette.Length; i++)
        {
            int colorIndex = i;
            var swatch = new Bitmap(20, 20);
            using (var g = Graphics.FromImage(swatch)) g.Clear(Theme.Palette[i].Color);
            _menuImages.Add(swatch);
            var item = DarkMenu.Item(Theme.Palette[i].Name, (_, _) => SetMenuCartColor(colorIndex));
            item.Image = swatch;
            item.Tag = colorIndex;
            _cartColor.DropDownItems.Add(item);
        }
        _cartVolume = DarkMenu.Item("Volume...", (_, _) => EditMenuCartVolume());
        _cartCopyToSounds = DarkMenu.Item("Copier le fichier dans « Sons » à l'assignation", (_, _) => ToggleCopyToSounds());
        _cartClear = DarkMenu.Item("Vider", (_, _) => ClearMenuCart());

        _cartMenu.Items.AddRange(new ToolStripItem[]
        {
            choose, _cartRename, _cartColor, _cartVolume,
            DarkMenu.Separator(), _cartCopyToSounds,
            DarkMenu.Separator(), _cartClear,
        });
        _cartMenu.Opening += OnCartMenuOpening;

        // --- menu d'un onglet ---
        DarkMenu.Style(_pageMenu);
        _pageDelete = DarkMenu.Item("Supprimer la page...", (_, _) => DeletePage(_menuPageIndex));
        _pageMenu.Items.Add(DarkMenu.Item("Renommer la page...", (_, _) => RenamePage(_menuPageIndex)));
        _pageMenu.Items.Add(_pageDelete);

        DarkMenu.Style(_outputPopup);
    }

    private void OnCartMenuOpening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _menuButton = _cartMenu.SourceControl as CartButton;
        var cart = _menuButton?.Cart;
        if (_live || cart is null) { e.Cancel = true; return; }

        bool filled = !cart.IsEmpty;
        _cartRename.Enabled = filled;
        _cartColor.Enabled = filled;
        _cartVolume.Enabled = filled;
        _cartClear.Enabled = filled;
        _cartCopyToSounds.Checked = _config.CopyToSounds;
        foreach (ToolStripMenuItem item in _cartColor.DropDownItems)
            item.Checked = (int)item.Tag! == cart.ColorIndex;
    }

    private void OnPageMenuRequested(int index, Point location)
    {
        if (_live) return;
        _menuPageIndex = index;
        _pageDelete.Enabled = _config.Pages.Count > 1;
        _pageMenu.Show(_tabs, location);
    }

    // ---------- sortie audio ----------

    private void PopulateOutputMenu(ToolStripItemCollection items)
    {
        items.Clear();
        var current = _engine.CurrentDeviceId;

        var def = DarkMenu.Item("Sortie par défaut de Windows", (_, _) => ChooseOutput(null));
        def.Checked = _engine.OutputAvailable && current is null;
        items.Add(def);
        items.Add(DarkMenu.Separator());

        var devices = _engine.GetDevices();
        if (devices.Count == 0)
        {
            var none = DarkMenu.Item("Aucun périphérique audio actif");
            none.Enabled = false;
            items.Add(none);
            return;
        }
        foreach (var d in devices)
        {
            string id = d.Id;
            var item = DarkMenu.Item(d.Name, (_, _) => ChooseOutput(id));
            item.Checked = id == current;
            items.Add(item);
        }
    }

    private void PopulatePflMenu(ToolStripItemCollection items)
    {
        items.Clear();
        var none = DarkMenu.Item("Aucune (pré-écoute désactivée)", (_, _) => ChoosePflOutput(null));
        none.Checked = _config.PflDeviceId is null;
        items.Add(none);
        items.Add(DarkMenu.Separator());
        foreach (var d in _pfl.GetDevices())
        {
            string id = d.Id;
            var item = DarkMenu.Item(d.Name, (_, _) => ChoosePflOutput(id));
            item.Checked = id == _config.PflDeviceId;
            items.Add(item);
        }
    }

    private void ChoosePflOutput(string? deviceId)
    {
        try
        {
            if (deviceId is null)
            {
                _pfl.CloseOutputDevice();
            }
            else
            {
                var r = _pfl.OpenOutput(deviceId, allowDefaultFallback: false);
                if (!r.Ok)
                {
                    ShowMessage($"Sortie pré-écoute impossible : {r.Error}");
                    return;
                }
                if (deviceId == _engine.CurrentDeviceId)
                    ShowMessage("Attention : la pré-écoute utilise la même sortie que l'On Air.");
            }
            _config.PflDeviceId = deviceId;
            SaveConfig();
        }
        catch (Exception ex)
        {
            Logger.Error("Changement de sortie pré-écoute", ex);
            ShowMessage($"Sortie pré-écoute impossible : {ex.Message}");
        }
    }

    /// <summary>Menu des sorties audio ouvert en cliquant sur le bandeau rouge (fonctionne aussi en mode Live).</summary>
    private void ShowOutputPopup()
    {
        PopulateOutputMenu(_outputPopup.Items);
        _outputPopup.Show(Cursor.Position);
    }

    private void ChooseOutput(string? deviceId)
    {
        try
        {
            var result = _engine.OpenOutput(deviceId);
            if (!result.Ok)
            {
                _outputLostText = "AUCUNE SORTIE AUDIO - cliquez ici pour en choisir une";
                ShowMessage($"Sortie audio impossible : {result.Error}");
                return;
            }

            _outputLostText = null;
            if (result.FellBackToDefault)
            {
                ShowMessage("Cette sortie n'est pas disponible : sortie par défaut de Windows utilisée.");
                return; // on garde le choix mémorisé tel quel
            }

            _config.OutputDeviceId = result.DeviceId;
            SaveConfig();
        }
        catch (Exception ex)
        {
            Logger.Error("Changement de sortie audio", ex);
            ShowMessage($"Sortie audio impossible : {ex.Message}");
        }
        finally
        {
            UpdateBanner();
        }
    }
}
