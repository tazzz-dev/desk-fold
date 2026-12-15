using System;
using DeskFold.Core;
using DeskFold.Services;
using DeskFold.UI;

namespace DeskFold.Services;

public sealed class AppHost : IDisposable
{
    private readonly DesktopFileSystem _fileSystem = new();
    private readonly SystemClock _clock = new();
    private readonly ShellFileOperations _shellOperations = new();
    private readonly ShellLauncher _launcher = new();
    private readonly AutostartService _autostart = new();
    private readonly LayoutStore _store;

    private IconProvider? _icons;
    private DesktopController? _controller;
    private TrayIcon? _tray;
    private bool _disposed;

    public AppHost()
    {
        _store = new LayoutStore(_fileSystem, _clock);
    }

    public void Start()
    {
        var firstRun = !_fileSystem.FileExists(_store.ConfigPath);
        var config = _store.Load();

        _icons = new IconProvider(config.Settings.IconCacheLimit);

        if (firstRun)
        {
            _autostart.SetEnabled(config.Settings.Autostart);
        }

        _controller = new DesktopController(config, _store, _fileSystem, _shellOperations, _launcher, _icons);
        _controller.Start();
        _tray = new TrayIcon(_controller, _autostart);

        Logger.Info($"DeskFold dimulai dengan {config.Folders.Count} tile.");

        if (config.Folders.Count == 0)
        {
            _controller.NotifyMessage(
                "DeskFold berjalan di tray. Klik kanan ikonnya (di area ^ bila tersembunyi) lalu pilih \"Buat tile dari folder…\".");
        }
    }

    public void HandleActivation()
    {
        _controller?.NotifyMessage(
            "DeskFold sudah berjalan. Ikonnya ada di tray — klik ^ bila tidak terlihat, lalu klik kanan untuk membuat tile.");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tray?.Dispose();
        _tray = null;
        _controller?.Dispose();
        _controller = null;
        _icons?.Dispose();
        _icons = null;
    }
}
