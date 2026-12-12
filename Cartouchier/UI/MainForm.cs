using Cartouchier.Models;
using Cartouchier.Services;

namespace Cartouchier.UI;

public sealed class MainForm : Form
{
    private readonly AppConfig _config;
    private readonly ConfigStore _store;

    public MainForm(AppConfig config, ConfigStore store)
    {
        _config = config;
        _store = store;
        Text = "Cartouchier - Vichy Radio";
        BackColor = Color.FromArgb(18, 18, 18);
        ForeColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1200, 800);
    }
}
