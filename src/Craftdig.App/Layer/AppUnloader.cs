namespace Craftdig;

[AppLoader]
public class AppUnloader(Log log)
{
    public void Run() => log.Info("App unloaded");
}
