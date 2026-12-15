using System;
using System.IO;
using System.Windows.Threading;

namespace DeskFold.Services;

public sealed class FolderWatcher : IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly FileSystemWatcher? _watcher;
    private bool _disposed;

    public FolderWatcher(string path)
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _timer.Tick += OnTimerTick;

        try
        {
            _watcher = new FileSystemWatcher(path)
            {
                NotifyFilter = NotifyFilters.FileName
                               | NotifyFilters.DirectoryName
                               | NotifyFilters.LastWrite
                               | NotifyFilters.Size
                               | NotifyFilters.Attributes,
                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };

            _watcher.Created += OnFileSystemEvent;
            _watcher.Deleted += OnFileSystemEvent;
            _watcher.Changed += OnFileSystemEvent;
            _watcher.Renamed += OnFileSystemEvent;
            _watcher.Error += OnError;
        }
        catch (ArgumentException)
        {
            _watcher = null;
        }
        catch (IOException)
        {
            _watcher = null;
        }
        catch (UnauthorizedAccessException)
        {
            _watcher = null;
        }
    }

    public event EventHandler? Changed;

    public bool IsWatching => _watcher is not null;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTimerTick;

        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Created -= OnFileSystemEvent;
            _watcher.Deleted -= OnFileSystemEvent;
            _watcher.Changed -= OnFileSystemEvent;
            _watcher.Renamed -= OnFileSystemEvent;
            _watcher.Error -= OnError;
            _watcher.Dispose();
        }
    }

    private void OnFileSystemEvent(object sender, FileSystemEventArgs e) => Schedule();

    private void OnError(object sender, ErrorEventArgs e) => Schedule();

    private void Schedule()
    {
        if (_disposed)
        {
            return;
        }

        var dispatcher = _timer.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            RestartTimer();
            return;
        }

        dispatcher.BeginInvoke(new Action(RestartTimer));
    }

    private void RestartTimer()
    {
        if (_disposed)
        {
            return;
        }

        _timer.Stop();
        _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _timer.Stop();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
