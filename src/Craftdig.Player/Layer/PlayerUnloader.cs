namespace Craftdig;

[PlayerLoader]
public class PlayerUnloader(Log log, DimensionEnt dimension)
{
    public void Run() => log.Info("Player unloaded from {0}", dimension.Name);
}
