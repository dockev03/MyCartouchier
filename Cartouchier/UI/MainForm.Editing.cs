using Cartouchier.Models;
using Cartouchier.Services;

namespace Cartouchier.UI;

/// <summary>Édition : assignation des fichiers, renommage, couleur, volume, pages. Désactivée en mode Live.</summary>
public sealed partial class MainForm
{
    private bool _live;

    /// <summary>Active ou coupe tout ce qui modifie la configuration (glisser-déposer, menus, gestion des pages).</summary>
    private void ApplyEditMode()
    {
        bool edit = !_live;
        foreach (var b in _grid.Buttons)
        {
            b.AllowDrop = edit;
            b.ContextMenuStrip = edit ? _cartMenu : null;
            b.EditMode = edit;
        }
        _tabs.ShowAddButton = edit;
        _menu.Visible = edit;
    }

    // ---------- actions du menu clic droit ----------

    private Cart? MenuCart => _live ? null : _menuButton?.Cart;

    private void ChooseFileForMenuCart()
    {
        var cart = MenuCart;
        if (cart is null) return;

        using var dialog = new OpenFileDialog
        {
            Title = "Choisir un fichier audio",
            Filter = "Fichiers audio (MP3, WAV, FLAC, M4A, AAC, AIFF)|*.mp3;*.wav;*.flac;*.m4a;*.aac;*.aif;*.aiff|Tous les fichiers|*.*",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = Directory.Exists(AppPaths.SoundsDir) ? AppPaths.SoundsDir : "",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) AssignFile(cart, dialog.FileName);
    }

    private void RenameMenuCart()
    {
        var cart = MenuCart;
        if (cart is null || cart.IsEmpty) return;
        var title = Dialogs.Prompt(this, "Renommer la cartouche", "Titre de la cartouche :", cart.Title);
        if (title is null) return;
        cart.Title = title;
        RefreshButton(cart);
        SaveConfig();
    }

    private void SetMenuCartColor(int colorIndex)
    {
        var cart = MenuCart;
        if (cart is null || cart.IsEmpty) return;
        cart.ColorIndex = Math.Clamp(colorIndex, 0, Cart.PaletteSize - 1);
        RefreshButton(cart);
        SaveConfig();
    }

    private void EditMenuCartVolume()
    {
        var cart = MenuCart;
        if (cart is null || cart.IsEmpty) return;
        var chosen = Dialogs.AskVolume(this, "Volume de la cartouche", cart.Volume, v =>
        {
            cart.Volume = v;
            _engine.SetCartVolume(cart, v); _pfl.SetCartVolume(cart, v); // aperçu en direct si la cartouche joue
        });
        if (chosen is not null) SaveConfig();
    }

    private void ClearMenuCart()
    {
        var cart = MenuCart;
        if (cart is null || cart.IsEmpty) return;
        StopCart(cart);
        cart.Clear();
        RefreshButton(cart);
        SaveConfig();
    }

    private void ToggleCopyToSounds()
    {
        _config.CopyToSounds = !_config.CopyToSounds;
        SaveConfig();
    }

    // ---------- assignation d'un fichier ----------

    private void OnFileDropped(CartButton button, string path)
    {
        if (_live || button.Cart is null) return;
        AssignFile(button.Cart, path);
    }

    /// <summary>Vérifie le fichier (lisible, durée), le copie dans « Sons » si demandé, puis l'assigne. Jamais d'exception.</summary>
    private bool AssignFile(Cart cart, string sourcePath)
    {
        try
        {
            if (Directory.Exists(sourcePath))
            {
                ShowMessage("Déposez un fichier audio, pas un dossier.");
                return false;
            }

            string ext = Path.GetExtension(sourcePath);
            if (!AudioEngine.SupportedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            {
                ShowMessage($"Format non pris en charge ({(ext.Length == 0 ? "sans extension" : ext)}). Formats : MP3, WAV, FLAC, M4A/AAC, AIFF.");
                return false;
            }

            TimeSpan duration;
            try
            {
                duration = AudioEngine.ProbeDuration(sourcePath);
            }
            catch (Exception ex)
            {
                Logger.Error($"Fichier audio illisible : {sourcePath}", ex);
                ShowMessage($"Fichier audio illisible : {Path.GetFileName(sourcePath)} ({ex.Message})");
                return false;
            }

            string finalPath = sourcePath;
            if (_config.CopyToSounds && !AppPaths.IsInSounds(sourcePath))
            {
                var previous = Cursor.Current;
                Cursor.Current = Cursors.WaitCursor;
                try
                {
                    finalPath = CopyIntoSounds(sourcePath);
                }
                catch (Exception ex)
                {
                    Logger.Error($"Copie dans Sons impossible : {sourcePath}", ex);
                    ShowMessage($"Copie dans « Sons » impossible ({ex.Message}) : le fichier est utilisé depuis son emplacement d'origine.");
                    finalPath = sourcePath;
                }
                finally
                {
                    Cursor.Current = previous;
                }
            }

            StopCart(cart);
            cart.FilePath = AppPaths.ToStored(finalPath);
            cart.Title = Path.GetFileNameWithoutExtension(sourcePath);
            cart.DurationSeconds = duration.TotalSeconds;
            cart.IsMissing = false;
            RefreshButton(cart);
            SaveConfig();
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("Assignation d'un fichier", ex);
            ShowMessage($"Assignation impossible : {ex.Message}");
            return false;
        }
    }

    /// <summary>Copie dans le dossier « Sons » (fichier .part puis renommage, nom unique si conflit). Retourne le chemin de la copie.</summary>
    private static string CopyIntoSounds(string sourcePath)
    {
        Directory.CreateDirectory(AppPaths.SoundsDir);
        string name = Path.GetFileNameWithoutExtension(sourcePath);
        string ext = Path.GetExtension(sourcePath);

        string target = Path.Combine(AppPaths.SoundsDir, name + ext);
        for (int n = 2; File.Exists(target); n++)
        {
            if (IsSameFile(sourcePath, target)) return target; // déjà copié : on le réutilise
            target = Path.Combine(AppPaths.SoundsDir, $"{name} ({n}){ext}");
        }

        string partial = target + ".part";
        File.Copy(sourcePath, partial, overwrite: true);
        File.Move(partial, target);
        return target;
    }

    private static bool IsSameFile(string a, string b)
    {
        var fa = new FileInfo(a);
        var fb = new FileInfo(b);
        return fa.Length == fb.Length && fa.LastWriteTimeUtc == fb.LastWriteTimeUtc;
    }

    // ---------- pages ----------

    private void AddPage()
    {
        if (_live) return;
        var name = Dialogs.Prompt(this, "Nouvelle page", "Nom de la page :", $"Page {_config.Pages.Count + 1}");
        if (name is null) return;
        _config.Pages.Add(new Page(name));
        _pageIndex = _config.Pages.Count - 1;
        RefreshTabs();
        SelectPage(_pageIndex);
        SaveConfig();
    }

    private void RenamePage(int index)
    {
        if (_live || index < 0 || index >= _config.Pages.Count) return;
        var name = Dialogs.Prompt(this, "Renommer la page", "Nom de la page :", _config.Pages[index].Name);
        if (name is null) return;
        _config.Pages[index].Name = name;
        RefreshTabs();
        SaveConfig();
    }

    private void DeletePage(int index)
    {
        if (_live || index < 0 || index >= _config.Pages.Count) return;
        if (_config.Pages.Count <= 1)
        {
            ShowMessage("Impossible de supprimer la dernière page.");
            return;
        }

        var page = _config.Pages[index];
        var answer = MessageBox.Show(this,
            $"Supprimer la page « {page.Name} » et ses {Page.CartCount} cartouches ?\n\nLes fichiers audio ne sont pas supprimés.",
            "Supprimer la page", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        foreach (var cart in page.Carts) StopCart(cart);
        _config.Pages.RemoveAt(index);

        int target = _pageIndex;
        if (index < _pageIndex) target--;
        else if (index == _pageIndex) target = Math.Min(index, _config.Pages.Count - 1);
        _pageIndex = Math.Clamp(target, 0, _config.Pages.Count - 1);

        RefreshTabs();
        SelectPage(_pageIndex);
        SaveConfig();
    }
}
