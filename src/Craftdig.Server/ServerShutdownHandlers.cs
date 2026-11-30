namespace Craftdig;

[Server]
public class ServerShutdownHandlers(Log log, ServerShutdownAction shutdown)
{
    private readonly Lock gate = new();
    private bool shuttingDown;

    public void Register()
    {
        Console.CancelKeyPress += OnCancel;
        AppDomain.CurrentDomain.ProcessExit += OnExit;
    }

    public void Unregister()
    {
        Console.CancelKeyPress -= OnCancel;
        AppDomain.CurrentDomain.ProcessExit -= OnExit;
    }

    private void OnCancel(object? sender, ConsoleCancelEventArgs args)
    {
        args.Cancel = true;
        ShutDown();
    }

    private void OnExit(object? sender, EventArgs args) => ShutDown();

    private void ShutDown()
    {
        lock (gate)
        {
            if (shuttingDown)
                return;

            shuttingDown = true;
            log.Info("Shutdown requested");
            shutdown.Run();
        }
    }
}
