using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace BingoOverlay.Services;

public sealed class TrayApplicationContext : ApplicationContext
{
    public const string BaseUrl = "http://localhost:8888";

    private readonly WebApplication _app;
    private readonly NotifyIcon _notifyIcon;
    private bool _isShuttingDown;

    public TrayApplicationContext(WebApplication app)
    {
        _app = app;

        var menu = new ContextMenuStrip();

        var infoItem = new ToolStripMenuItem($"BingoOverlay {AutoUpdater.CurrentVersionText}") { Enabled = false };

        var adminItem = new ToolStripMenuItem("Otwórz panel admina");
        adminItem.Click += (_, _) => OpenUrl($"{BaseUrl}/Admin");

        var overlayItem = new ToolStripMenuItem("Otwórz overlay w przeglądarce");
        overlayItem.Click += (_, _) => OpenUrl(BaseUrl);

        var copyItem = new ToolStripMenuItem("Kopiuj adres overlayu (OBS)");
        copyItem.Click += (_, _) =>
        {
            try { Clipboard.SetText(BaseUrl); } catch { /* schowek zajęty */ }
        };

        var releasesItem = new ToolStripMenuItem("Strona wydań (GitHub)");
        releasesItem.Click += (_, _) => OpenUrl("https://github.com/Luu888/BingoOverlay/releases");

        var closeItem = new ToolStripMenuItem("Zamknij BingoOverlay");
        closeItem.Click += async (_, _) => await ShutdownAsync();

        menu.Items.Add(infoItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(adminItem);
        menu.Items.Add(overlayItem);
        menu.Items.Add(copyItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(releasesItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(closeItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "BingoOverlay – działa",
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => OpenUrl($"{BaseUrl}/Admin");
    }

    private static Icon LoadIcon()
    {
        try
        {
            return Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        }
        catch
        {
            return SystemIcons.Application;
        }
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });

    private async Task ShutdownAsync()
    {
        if (_isShuttingDown) return;
        _isShuttingDown = true;
        _notifyIcon.Visible = false;

        try
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
        finally
        {
            _notifyIcon.Dispose();
            ExitThread();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _notifyIcon.Dispose();
        base.Dispose(disposing);
    }
}
