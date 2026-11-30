namespace Craftdig;

[World]
public class WorldMultiplayerRuntime(
    WorldIdentityRefresh identityRefresh,
    WorldPresenceClient presence,
    WorldIdentitySession identity,
    WorldSocket socket,
    WorldSocketLoop transport)
{
    public bool Connected => socket.Connected;
    public BeginTerrainLoadCommand? PendingArrival => transport.PendingArrival;

    public void Start()
    {
        identityRefresh.Start();
        presence.Start();
        transport.Start();
        socket.Send<SpawnPlayerCommand>();
    }

    public void Disconnect() => socket.Disconnect();
    public void ViewReady() => transport.ViewReady();

    public void Stop()
    {
        presence.Stop();
        identityRefresh.Stop();
        transport.Stop();
        identity.Dispose();
    }

    public void ReleaseSocket() => socket.ReleaseState();
}
