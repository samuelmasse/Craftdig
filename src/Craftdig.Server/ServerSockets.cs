namespace Craftdig;

[Server]
public class ServerSockets
{
    private readonly Lock gate = new();
    private readonly List<ServerSocketConnection> list = [];
    private readonly List<NetSocket> connected = [];
    private readonly List<ServerSocketConnection> completed = [];

    public void Add(ServerSocketConnection connection)
    {
        lock (gate)
        {
            list.Add(connection);
            completed.EnsureCapacity(list.Count);
        }
    }

    public ReadOnlySpan<NetSocket> BeginTick()
    {
        lock (gate)
        {
            connected.Clear();

            foreach (var connection in list)
            {
                if (connection.Socket.Connected)
                    connected.Add(connection.Socket);
                else if (connection.IsCompleted && connection.Socket.ServerState.PresenceConnection?.IsReleased != false)
                    completed.Add(connection);
            }
        }

        return CollectionsMarshal.AsSpan(connected);
    }

    public void ReleaseCompleted()
    {
        lock (gate)
        {
            foreach (var connection in completed)
            {
                list.Remove(connection);
                connection.Socket.ReleaseState();
            }

            completed.Clear();
        }
    }

    public int CountAuthenticated()
    {
        lock (gate)
        {
            int count = 0;

            foreach (var item in list)
            {
                if (item.Socket.Connected && item.Socket.ServerState.IsAuthenticated)
                    count++;
            }

            return count;
        }
    }

    public int CountUnauthenticated()
    {
        lock (gate)
        {
            int count = 0;

            foreach (var item in list)
            {
                if (item.Socket.Connected && !item.Socket.ServerState.IsAuthenticated)
                    count++;
            }

            return count;
        }
    }

    public void ForEach(Action<NetSocket> handler)
    {
        lock (gate)
        {
            foreach (var item in list)
            {
                if (item.Socket.Connected)
                    handler(item.Socket);
            }
        }
    }
}
