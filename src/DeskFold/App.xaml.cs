using System;
using System.Threading;
using System.Windows;
using DeskFold.Services;
using DeskFold.UI;

namespace DeskFold;

public partial class App : Application
{
    private const string ActivationEventName = @"Local\DeskFold.Activate";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _activationEvent;
    private Thread? _activationThread;
    private AppHost? _host;
    private volatile bool _stopping;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, @"Local\DeskFold.SingleInstance", out var createdNew);
        _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);

        if (!createdNew)
        {
            Logger.Info("Instance kedua dijalankan; meminta instance utama memberi tanda.");
            try
            {
                _activationEvent.Set();
            }
            catch (ObjectDisposedException)
            {
            }

            _activationEvent.Dispose();
            _activationEvent = null;
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            Logger.Error(args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Logger.Error(args.ExceptionObject as Exception ?? new InvalidOperationException("unknown"));

        _host = new AppHost();
        _host.Start();

        _activationThread = new Thread(ListenForActivation)
        {
            IsBackground = true,
            Name = "DeskFold activation listener"
        };
        _activationThread.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _stopping = true;
        _activationEvent?.Set();

        _host?.Dispose();
        _host = null;

        if (_activationThread is not null)
        {
            _activationThread.Join(TimeSpan.FromMilliseconds(500));
            _activationThread = null;
        }

        _activationEvent?.Dispose();
        _activationEvent = null;

        if (_singleInstanceMutex is not null)
        {
            try
            {
                _singleInstanceMutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }

            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }

        base.OnExit(e);
    }

    private void ListenForActivation()
    {
        while (!_stopping)
        {
            bool signaled;
            try
            {
                signaled = _activationEvent?.WaitOne(400) ?? false;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (!signaled)
            {
                continue;
            }

            Logger.Info("Tanda aktivasi diterima dari instance kedua.");
            Dispatcher.BeginInvoke(new Action(() => _host?.HandleActivation()));
        }
    }
}
