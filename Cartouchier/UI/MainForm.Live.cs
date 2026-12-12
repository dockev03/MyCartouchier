using System.Drawing.Imaging;
using Cartouchier.Services;

namespace Cartouchier.UI;

/// <summary>Plein écran, mode Live, logo de l'association.</summary>
public sealed partial class MainForm
{
    private bool _fullscreen;
    private bool _fullscreenBeforeLive;
    private FormWindowState _stateBeforeFullscreen;
    private Rectangle _boundsBeforeFullscreen;

    private ToolStripMenuItem _viewFullscreen = null!;
    private ToolStripMenuItem _viewLive = null!;

    /// <summary>Entrées de menu : Options > Logo..., menu Affichage.</summary>
    private void BuildExtraMenus(MenuStrip menu, ToolStripMenuItem options)
    {
        options.DropDownItems.Add(DarkMenu.Item("Logo...", (_, _) => ChooseLogo()));

        _viewFullscreen = DarkMenu.Item("Plein écran", (_, _) => ToggleFullscreen());
        _viewFullscreen.ShortcutKeyDisplayString = "F11";
        _viewLive = DarkMenu.Item("Mode Live", (_, _) => ToggleLive());
        _viewLive.ShortcutKeyDisplayString = "Ctrl+L";

        var view = DarkMenu.Item("Affichage");
        view.DropDownItems.Add(_viewFullscreen);
        view.DropDownItems.Add(_viewLive);
        view.DropDownOpening += (_, _) => _viewFullscreen.Checked = _fullscreen;
        menu.Items.Add(view);
    }

    // ---------- plein écran ----------

    private void ToggleFullscreen() => SetFullscreen(!_fullscreen);

    private void SetFullscreen(bool on)
    {
        if (on == _fullscreen) return;

        SuspendLayout();
        if (on)
        {
            _stateBeforeFullscreen = WindowState;
            _boundsBeforeFullscreen = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            // Normal -> sans bordure -> maximisé : seul l'ordre qui recouvre aussi la barre des tâches
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.Sizable;
            if (_stateBeforeFullscreen == FormWindowState.Maximized) WindowState = FormWindowState.Maximized;
            else Bounds = _boundsBeforeFullscreen;
        }
        _fullscreen = on;
        ResumeLayout(true);
    }

    // ---------- mode Live ----------

    private void ToggleLive()
    {
        if (!_live)
        {
            EnterLive();
            return;
        }

        var answer = MessageBox.Show(this, "Quitter le mode Live et réactiver l'édition ?", "Mode Live",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer == DialogResult.Yes) ExitLive();
    }

    private void EnterLive()
    {
        _cartMenu.Close();
        _pageMenu.Close();
        _outputPopup.Close();

        _fullscreenBeforeLive = _fullscreen;
        _live = true;
        SetFullscreen(true);
        ApplyEditMode();
        _liveBadge.Visible = true;
        LayoutHeader();
    }

    private void ExitLive()
    {
        _live = false;
        if (!_fullscreenBeforeLive) SetFullscreen(false);
        ApplyEditMode();
        _liveBadge.Visible = false;
        LayoutHeader();
    }

    // ---------- logo ----------

    /// <summary>Charge logo.png (copie en mémoire : le fichier n'est pas verrouillé). Sans logo : le nom texte reste affiché.</summary>
    private void LoadLogo()
    {
        var old = _logoBox.Image;
        _logoBox.Image = null;
        old?.Dispose();

        try
        {
            if (File.Exists(AppPaths.LogoFile))
            {
                using var stream = new MemoryStream(File.ReadAllBytes(AppPaths.LogoFile));
                using var source = Image.FromStream(stream);
                _logoBox.Image = new Bitmap(source);
            }
        }
        catch (Exception ex)
        {
            Logger.Error("logo.png illisible", ex);
            ShowMessage("logo.png illisible : le nom texte est affiché à la place.");
        }

        _logoBox.Visible = _logoBox.Image is not null;
        _brand.Visible = _logoBox.Image is null;
        LayoutHeader();
    }

    private void ChooseLogo()
    {
        if (_live) return;
        using var dialog = new OpenFileDialog
        {
            Title = "Choisir le logo de l'association",
            Filter = "Images (PNG, JPG, BMP, GIF)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Tous les fichiers|*.*",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            if (!string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(AppPaths.LogoFile), StringComparison.OrdinalIgnoreCase))
            {
                // On décode l'image (ce qui la valide), puis on l'enregistre en PNG à côté de l'exe.
                string temp = AppPaths.LogoFile + ".tmp";
                using (var source = Image.FromFile(dialog.FileName))
                using (var copy = new Bitmap(source))
                    copy.Save(temp, ImageFormat.Png);
                File.Move(temp, AppPaths.LogoFile, overwrite: true);
            }
            LoadLogo();
        }
        catch (Exception ex)
        {
            Logger.Error("Choix du logo", ex);
            ShowMessage($"Logo impossible : {ex.Message}");
        }
    }
}
