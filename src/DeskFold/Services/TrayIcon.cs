using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DeskFold.Interop;
using DeskFold.Services;
using DeskFold.UI;

namespace DeskFold.Services;

public sealed class TrayIcon : IDisposable
{
    private readonly DesktopController _controller;
    private readonly AutostartService _autostart;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _visibilityItem;
    private readonly ToolStripMenuItem _autostartItem;
    private IntPtr _iconHandle;
    private bool _disposed;

    public TrayIcon(DesktopController controller, AutostartService autostart)
    {
        _controller = controller;
        _autostart = autostart;

        var icon = CreateIcon();
        var menu = new ContextMenuStrip();

        var create = new ToolStripMenuItem("Buat tile dari folder…");
        create.Click += (_, _) => _controller.CreateTileFromDialog();

        _visibilityItem = new ToolStripMenuItem(VisibilityText());
        _visibilityItem.Click += (_, _) =>
        {
            _controller.ToggleTilesVisible();
            _visibilityItem.Text = VisibilityText();
        };

        _autostartItem = new ToolStripMenuItem("Aktif otomatis saat login", null, OnToggleAutostart)
        {
            Checked = _autostart.IsEnabled()
        };

        var exit = new ToolStripMenuItem("Keluar");
        exit.Click += (_, _) => _controller.RequestExit();

        menu.Items.Add(create);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_visibilityItem);
        menu.Items.Add(_autostartItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exit);

        _notifyIcon = new NotifyIcon
        {
            Icon = icon,
            Text = "DeskFold",
            Visible = true,
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => _controller.CreateTileFromDialog();
        _controller.Notify += ShowBalloon;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _controller.Notify -= ShowBalloon;

        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();

        if (_iconHandle != IntPtr.Zero)
        {
            NativeMethods.DestroyIcon(_iconHandle);
            _iconHandle = IntPtr.Zero;
        }
    }

    private string VisibilityText() =>
        _controller.TilesVisible ? "Sembunyikan tile" : "Tampilkan tile";

    private void OnToggleAutostart(object? sender, EventArgs e)
    {
        var enabled = !_autostartItem.Checked;
        _autostart.SetEnabled(enabled);
        _autostartItem.Checked = enabled;
        _controller.SetAutostart(enabled);
    }

    private void ShowBalloon(string message)
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.ShowBalloonTip(4000, "DeskFold", message, ToolTipIcon.Info);
    }

    private Icon CreateIcon()
    {
        using var bitmap = new Bitmap(16, 16);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            using var surface = new SolidBrush(Color.FromArgb(255, 0, 120, 212));
            using var page = new SolidBrush(Color.White);
            graphics.FillRectangle(surface, 0, 0, 16, 16);
            graphics.FillRectangle(page, 3, 3, 4, 4);
            graphics.FillRectangle(page, 9, 3, 4, 4);
            graphics.FillRectangle(page, 3, 9, 4, 4);
            graphics.FillRectangle(page, 9, 9, 4, 4);
        }

        _iconHandle = bitmap.GetHicon();
        using var handleIcon = Icon.FromHandle(_iconHandle);
        return (Icon)handleIcon.Clone();
    }
}
