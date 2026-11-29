namespace Craftdig;

[Server]
public class ServerShutdownHandlers(Log log, ServerShutdownAction shutdown)
{
    private bool shuttingDown;

    public void Register()
    {
        Console.CancelKeyPress += OnCancel;
        AppDomain.CurrentDomain.ProcessExit += OnExit;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    public void Unregister()
    {
        Console.CancelKeyPress -= OnCancel;
        AppDomain.CurrentDomain.ProcessExit -= OnExit;
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
    }

    private void OnCancel(object? sender, ConsoleCancelEventArgs args)
    {
        args.Cancel = true;
        ShutDown();
    }

    private void OnExit(object? sender, EventArgs args) => ShutDown();

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs args) => ShutDown();

    private void ShutDown()
    {
        lock (this)
        {
            if (shuttingDown)
                return;

            shuttingDown = true;
            log.Info("Received SIGTERM");
            shutdown.Run();
        }
    }
}
