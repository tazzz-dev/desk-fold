using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using DeskFold.Core;
using DeskFold.Services;
using Microsoft.Win32;

namespace DeskFold.UI;

public sealed class DesktopController : IDisposable
{
    private readonly DeskFoldConfig _config;
    private readonly LayoutStore _store;
    private readonly IFileSystem _fileSystem;
    private readonly IShellOps _shellOperations;
    private readonly IProcessLauncher _launcher;
    private readonly IconProvider _icons;

    private readonly List<DesktopLayerHost> _hosts = new();
    private readonly Dictionary<string, TileView> _tiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FolderWatcher> _watchers = new(StringComparer.OrdinalIgnoreCase);

    private FolderPanelWindow? _panel;
    private TileView? _lastPanelTile;
    private DateTime _panelClosedAt = DateTime.MinValue;
    private bool _started;
    private bool _disposed;

    public DesktopController(
        DeskFoldConfig config,
        LayoutStore store,
        IFileSystem fileSystem,
        IShellOps shellOperations,
        IProcessLauncher launcher,
        IconProvider icons)
    {
        _config = config;
        _store = store;
        _fileSystem = fileSystem;
        _shellOperations = shellOperations;
        _launcher = launcher;
        _icons = icons;
    }

    public event Action<string>? Notify;

    public void NotifyMessage(string message) => Notify?.Invoke(message);

    public bool TilesVisible => _config.Settings.TilesVisible;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        BuildHosts();
        SyncTiles();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public void Persist()
    {
        try
        {
            _store.Save(_config);
        }
        catch (IOException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Gagal menyimpan konfigurasi.");
        }
        catch (UnauthorizedAccessException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Tidak punya izin menulis konfigurasi.");
        }
    }

    public ListingResult ListOrdered(string directoryPath, IReadOnlyList<string> order) =>
        DirectoryListing.ReadOrdered(_fileSystem, directoryPath, order);

    public BitmapSource Icon(string path, EntryKind kind, int size) => _icons.Get(path, kind, size);

    public bool Launch(string path) => _launcher.TryLaunch(path);

    public void DropInto(string targetDirectory, string[] sources, DropModifier modifier)
    {
        if (sources.Length == 0)
        {
            return;
        }

        try
        {
            var moves = new List<string>();
            var copies = new List<string>();
            foreach (var source in sources)
            {
                if (DropPlanner.Plan(source, targetDirectory, modifier) == DropOperation.Move)
                {
                    moves.Add(source);
                }
                else
                {
                    copies.Add(source);
                }
            }

            if (moves.Count > 0)
            {
                _shellOperations.Move(moves, targetDirectory);
            }

            if (copies.Count > 0)
            {
                _shellOperations.Copy(copies, targetDirectory);
            }
        }
        catch (COMException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Operasi file gagal: " + exception.Message);
        }
        catch (IOException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Operasi file gagal: " + exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Operasi file gagal: " + exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Operasi file gagal: " + exception.Message);
        }
    }

    public RenameVerdict ValidateRename(string directoryPath, string currentName, string proposedName)
    {
        var listing = DirectoryListing.Read(_fileSystem, directoryPath);
        var siblings = new List<string>(listing.Entries.Count);
        foreach (var entry in listing.Entries)
        {
            siblings.Add(entry.Name);
        }

        return RenameGuard.Validate(currentName, proposedName, siblings);
    }

    public bool Rename(string directoryPath, string currentName, string proposedName, out string? error)
    {
        error = null;
        var verdict = ValidateRename(directoryPath, currentName, proposedName);
        if (verdict.Status == RenameStatus.Unchanged)
        {
            return true;
        }

        if (!verdict.Accepted)
        {
            error = verdict.Message;
            return false;
        }

        var trimmed = proposedName.Trim();

        try
        {
            _fileSystem.RenameFile(
                Path.Combine(directoryPath, currentName),
                Path.Combine(directoryPath, trimmed));
        }
        catch (IOException exception)
        {
            Logger.Error(exception);
            error = $"Ganti nama gagal: \"{trimmed}\" tidak bisa dipakai.";
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Logger.Error(exception);
            error = "Ganti nama gagal: akses ditolak.";
            return false;
        }

        UpdateOrderAfterRename(directoryPath, currentName, trimmed);
        Persist();
        SyncTilePreviewsFor(directoryPath);
        return true;
    }

    public void DeleteToRecycleBin(IReadOnlyList<string> paths)
    {
        try
        {
            _shellOperations.DeleteToRecycleBin(paths);
        }
        catch (COMException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Hapus gagal: " + exception.Message);
        }
        catch (IOException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Hapus gagal: " + exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Logger.Error(exception);
            Notify?.Invoke("Hapus gagal: akses ditolak.");
        }
    }

    public void TogglePanel(TileView tile)
    {
        if (_panel is not null && ReferenceEquals(_panel.Tile, tile))
        {
            ClosePanel(_panel);
            return;
        }

        if (_panel is null
            && ReferenceEquals(_lastPanelTile, tile)
            && (DateTime.UtcNow - _panelClosedAt).TotalMilliseconds < 250)
        {
            return;
        }

        ClosePanel(_panel);

        if (!_fileSystem.DirectoryExists(tile.Config.Path))
        {
            Notify?.Invoke("Folder tile tidak ditemukan. Pilih folder lain lewat klik kanan.");
            return;
        }

        var host = HostOf(tile);
        if (host is null)
        {
            return;
        }

        var panel = new FolderPanelWindow(this, tile);
        var size = panel.PanelSize;
        var tileRect = host.AbsoluteRectOf(tile);
        var absoluteWorkArea = new RectI(
            host.AbsoluteOrigin.X,
            host.AbsoluteOrigin.Y,
            host.LocalWorkArea.Width,
            host.LocalWorkArea.Height);
        var placement = GridGeometry.PlacePanel(tileRect, size, absoluteWorkArea);

        panel.Left = placement.X;
        panel.Top = placement.Y;
        panel.Show();
        panel.FocusInput();

        _panel = panel;
    }

    public void ClosePanel(FolderPanelWindow? panel)
    {
        if (panel is null)
        {
            return;
        }

        if (_panel is not null && ReferenceEquals(_panel, panel))
        {
            _panel = null;
        }

        if (panel.IsVisible)
        {
            panel.Close();
        }
    }

    public void PanelClosed(FolderPanelWindow panel)
    {
        _panelClosedAt = DateTime.UtcNow;
        _lastPanelTile = panel.Tile;

        if (_panel is not null && ReferenceEquals(_panel, panel))
        {
            _panel = null;
        }
    }

    public void CreateTileFromDialog()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Pilih folder yang akan tampil sebagai tile di desktop",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        AddTile(dialog.SelectedPath, displayName: null);
    }

    public void AddTile(string path, string? displayName)
    {
        if (!_fileSystem.DirectoryExists(path))
        {
            Notify?.Invoke("Folder tidak bisa diakses.");
            return;
        }

        var folder = new FolderTileConfig
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = displayName ?? DefaultName(path),
            Path = path,
            Monitor = _hosts.Count > 0 ? _hosts[0].DeviceName : string.Empty,
            Order = new List<string>()
        };

        AssignFirstFreeCell(folder);
        _config.Folders.Add(folder);
        Persist();

        var tile = CreateTile(folder);
        PlaceTile(tile);
        RefreshTile(tile);
    }

    public void SetAutostart(bool enabled)
    {
        if (_config.Settings.Autostart == enabled)
        {
            return;
        }

        _config.Settings.Autostart = enabled;
        Persist();
    }

    public void ToggleTilesVisible()
    {
        _config.Settings.TilesVisible = !_config.Settings.TilesVisible;
        Persist();

        foreach (var host in _hosts)
        {
            if (_config.Settings.TilesVisible)
            {
                host.Show();
                host.EnsureAtBottom();
            }
            else
            {
                host.Hide();
            }
        }
    }

    public void RequestExit() => Application.Current.Shutdown();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;

        foreach (var watcher in _watchers.Values)
        {
            watcher.Dispose();
        }

        _watchers.Clear();

        foreach (var tile in _tiles.Values)
        {
            DetachTileEvents(tile);
        }

        _tiles.Clear();
        CloseHosts();
    }

    private void BuildHosts()
    {
        var spec = _config.Settings.ToGridSpec();
        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            var area = screen.WorkingArea;
            var scale = DpiHelper.GetScale(area);
            var host = new DesktopLayerHost(
                screen.DeviceName,
                new RectI(area.X, area.Y, area.Width, area.Height),
                scale,
                spec);

            if (_config.Settings.TilesVisible)
            {
                host.Show();
            }

            _hosts.Add(host);
        }
    }

    private void CloseHosts()
    {
        foreach (var host in _hosts)
        {
            foreach (var tile in host.Tiles.ToList())
            {
                host.RemoveTile(tile);
            }

            host.Close();
        }

        _hosts.Clear();
    }

    private void RebuildHosts()
    {
        CloseHosts();
        BuildHosts();

        foreach (var tile in _tiles.Values)
        {
            PlaceTile(tile);
        }
    }

    private void SyncTiles()
    {
        var configured = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in _config.Folders)
        {
            configured.Add(folder.Id);
        }

        foreach (var stale in _tiles.Keys.Where(id => !configured.Contains(id)).ToList())
        {
            var tile = _tiles[stale];
            DetachTileEvents(tile);
            HostOf(tile)?.RemoveTile(tile);
            DetachWatcher(stale);
            _tiles.Remove(stale);
        }

        foreach (var folder in _config.Folders)
        {
            if (_tiles.ContainsKey(folder.Id))
            {
                continue;
            }

            CreateTile(folder);
        }

        foreach (var tile in _tiles.Values)
        {
            PlaceTile(tile);
            RefreshTile(tile);
        }
    }

    private TileView CreateTile(FolderTileConfig folder)
    {
        var tile = new TileView(folder);
        tile.Clicked += OnTileClicked;
        tile.MenuRequested += OnTileMenuRequested;
        tile.Dragged += OnTileDragged;
        tile.DragCompleted += OnTileDragCompleted;
        _tiles[folder.Id] = tile;
        return tile;
    }

    private void DetachTileEvents(TileView tile)
    {
        tile.Clicked -= OnTileClicked;
        tile.MenuRequested -= OnTileMenuRequested;
        tile.Dragged -= OnTileDragged;
        tile.DragCompleted -= OnTileDragCompleted;
    }

    private void PlaceTile(TileView tile)
    {
        var folder = tile.Config;
        var host = HostFor(folder) ?? _hosts.FirstOrDefault();
        if (host is null)
        {
            return;
        }

        var current = HostOf(tile);
        if (current is not null && !ReferenceEquals(current, host))
        {
            current.RemoveTile(tile);
        }

        var cell = GridGeometry.Clamp(new GridCell(folder.GridX, folder.GridY), host.Spec, host.LocalWorkArea);
        host.AddTile(tile, cell);
        folder.GridX = cell.Column;
        folder.GridY = cell.Row;
        folder.Monitor = host.DeviceName;
    }

    private void RefreshTile(TileView tile)
    {
        var folder = tile.Config;

        if (!_fileSystem.DirectoryExists(folder.Path))
        {
            tile.SetMissing();
            DetachWatcher(folder.Id);
            return;
        }

        if (!_watchers.ContainsKey(folder.Id))
        {
            AttachWatcher(tile);
        }

        var listing = DirectoryListing.ReadOrdered(_fileSystem, folder.Path, folder.Order);
        if (listing.AccessDenied)
        {
            tile.SetAccessDenied();
            return;
        }

        var preview = DirectoryListing.SelectPreview(listing.Entries);
        var icons = new List<TileIcon>(preview.Items.Count);
        foreach (var entry in preview.Items)
        {
            icons.Add(new TileIcon(_icons.Get(Path.Combine(folder.Path, entry.Name), entry.Kind, 48), entry.Kind));
        }

        tile.SetPreview(icons, preview.Overflow);
    }

    private void AttachWatcher(TileView tile)
    {
        DetachWatcher(tile.Config.Id);

        var folder = tile.Config;
        var watcher = new FolderWatcher(folder.Path);
        watcher.Changed += (_, _) => RefreshTile(tile);
        _watchers[folder.Id] = watcher;
    }

    private void DetachWatcher(string folderId)
    {
        if (_watchers.Remove(folderId, out var watcher))
        {
            watcher.Dispose();
        }
    }

    private void SyncTilePreviewsFor(string directoryPath)
    {
        foreach (var tile in _tiles.Values)
        {
            if (string.Equals(tile.Config.Path.TrimEnd('\\'), directoryPath.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                RefreshTile(tile);
            }
        }
    }

    private void UpdateOrderAfterRename(string directoryPath, string currentName, string newName)
    {
        foreach (var folder in _config.Folders)
        {
            if (!string.Equals(folder.Path.TrimEnd('\\'), directoryPath.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            folder.Order = folder.Order
                .Select(name => string.Equals(name, currentName, StringComparison.OrdinalIgnoreCase) ? newName : name)
                .ToList();
        }
    }

    private DesktopLayerHost? HostOf(TileView tile) =>
        tile.Parent is Canvas canvas
            ? _hosts.FirstOrDefault(host => ReferenceEquals(host.Content, canvas))
            : null;

    private DesktopLayerHost? HostFor(FolderTileConfig folder)
    {
        if (string.IsNullOrEmpty(folder.Monitor))
        {
            return null;
        }

        return _hosts.FirstOrDefault(host =>
            string.Equals(host.DeviceName, folder.Monitor, StringComparison.OrdinalIgnoreCase));
    }

    private void AssignFirstFreeCell(FolderTileConfig folder)
    {
        var host = _hosts.FirstOrDefault() ?? throw new InvalidOperationException("Tidak ada monitor.");
        var spec = host.Spec;
        var occupied = new HashSet<(int, int)>();
        foreach (var existing in _config.Folders)
        {
            if (string.Equals(existing.Monitor, host.DeviceName, StringComparison.OrdinalIgnoreCase))
            {
                occupied.Add((existing.GridX, existing.GridY));
            }
        }

        var maxColumn = Math.Max(0, (host.LocalWorkArea.Width - spec.CellSize) / spec.Stride);
        var maxRow = Math.Max(0, (host.LocalWorkArea.Height - spec.CellSize) / spec.Stride);

        for (var column = 0; column <= maxColumn; column++)
        {
            for (var row = 0; row <= maxRow; row++)
            {
                if (occupied.Add((column, row)))
                {
                    folder.Monitor = host.DeviceName;
                    folder.GridX = column;
                    folder.GridY = row;
                    return;
                }
            }
        }

        folder.Monitor = host.DeviceName;
        folder.GridX = 0;
        folder.GridY = 0;
    }

    private void OnTileClicked(object? sender, EventArgs e)
    {
        if (sender is TileView tile)
        {
            TogglePanel(tile);
        }
    }

    private void OnTileMenuRequested(object? sender, Point screenPoint)
    {
        if (sender is TileView tile)
        {
            ShowTileMenu(tile);
        }
    }

    private void ShowTileMenu(TileView tile)
    {
        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };

        var open = new MenuItem { Header = "Buka" };
        open.Click += (_, _) => TogglePanel(tile);

        var rename = new MenuItem { Header = "Ganti nama tampilan…" };
        rename.Click += (_, _) => RenameTileDisplay(tile);

        var choose = new MenuItem { Header = "Pilih folder lain…" };
        choose.Click += (_, _) => ChangeFolderPath(tile);

        var remove = new MenuItem { Header = "Hapus tile" };
        remove.Click += (_, _) => RemoveTile(tile);

        menu.Items.Add(open);
        menu.Items.Add(rename);
        menu.Items.Add(new Separator());
        menu.Items.Add(choose);
        menu.Items.Add(remove);
        menu.IsOpen = true;
    }

    private void RenameTileDisplay(TileView tile)
    {
        var name = TextPromptWindow.Ask("Ganti nama tile", "Nama yang tampil di bawah tile:", tile.Label);
        if (name is null)
        {
            return;
        }

        tile.Config.Name = name;
        tile.Refresh();
        Persist();
    }

    private void ChangeFolderPath(TileView tile)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Pilih folder pengganti untuk tile ini",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        tile.Config.Path = dialog.SelectedPath;
        tile.Config.Order = new List<string>();
        tile.Refresh();
        DetachWatcher(tile.Config.Id);
        RefreshTile(tile);
        Persist();
    }

    private void RemoveTile(TileView tile)
    {
        ClosePanel(_panel);
        DetachTileEvents(tile);
        HostOf(tile)?.RemoveTile(tile);
        DetachWatcher(tile.Config.Id);
        _tiles.Remove(tile.Config.Id);
        _config.Folders.Remove(tile.Config);
        Persist();
    }

    private void OnTileDragged(object? sender, Point topLeft)
    {
        if (sender is TileView tile && HostOf(tile) is { } host)
        {
            host.MoveTile(tile, topLeft);
        }
    }

    private void OnTileDragCompleted(object? sender, EventArgs e)
    {
        if (sender is not TileView tile || HostOf(tile) is not { } host)
        {
            return;
        }

        var cell = host.CellOf(tile);
        host.PlaceTile(tile, cell);
        tile.Config.GridX = cell.Column;
        tile.Config.GridY = cell.Row;
        tile.Config.Monitor = host.DeviceName;
        Persist();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_disposed)
            {
                return;
            }

            ClosePanel(_panel);
            RebuildHosts();
            SyncTiles();
        }));
    }

    private static string DefaultName(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        var name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? path : name;
    }
}
