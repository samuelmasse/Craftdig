namespace Craftdig;

public class ServerPlayerCommandQueue
{
    public const int MaxPendingCommands = 256;

    private readonly Lock gate = new();
    private readonly Queue<ServerPlayerCommand> queue = [];

    public int Count
    {
        get { lock (gate) return queue.Count; }
    }

    public bool TryEnqueue(ServerPlayerCommand command)
    {
        lock (gate)
        {
            if (queue.Count >= MaxPendingCommands)
                return false;

            queue.Enqueue(command);
            return true;
        }
    }

    public bool TryPeek(out ServerPlayerCommand command)
    {
        lock (gate)
            return queue.TryPeek(out command);
    }

    public bool TryDequeue(out ServerPlayerCommand command)
    {
        lock (gate)
            return queue.TryDequeue(out command);
    }
}
