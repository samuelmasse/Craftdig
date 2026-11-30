namespace Craftdig;

[Player]
public class PlayerInventoryActions(
    DimensionInventoryOperations operations,
    PlayerEnt player) : IPlayerInventoryActions
{
    private const int Capacity = 64;

    private readonly PendingAction[] pending = new PendingAction[Capacity];
    private readonly PlayerInventorySnapshot authoritative = new();
    private QueueState queue = new() { NextSequence = 1 };

    public void Submit(InventoryOperation operation)
    {
        if (!queue.Initialized || queue.Count == Capacity)
            return;

        pending[(queue.Start + queue.Count) % Capacity] = new()
        {
            Sequence = queue.NextSequence++,
            Operation = operation,
        };
        queue.Count++;
        operations.Apply(player, operation, out _);
    }

    public bool TryTakeUnsent(out uint sequence, out InventoryOperation operation)
    {
        for (int i = 0; i < queue.Count; i++)
        {
            ref var action = ref pending[(queue.Start + i) % Capacity];
            if (action.Sent || action.Status == PendingInventoryActionStatus.Rejected)
                continue;

            action.Sent = true;
            sequence = action.Sequence;
            operation = action.Operation;
            return true;
        }

        sequence = 0;
        operation = default;
        return false;
    }

    public void Acknowledge(uint sequence, bool accepted, long revision)
    {
        for (int i = 0; i < queue.Count; i++)
        {
            ref var action = ref pending[(queue.Start + i) % Capacity];
            if (action.Sequence != sequence)
                continue;

            action.Status = accepted ? PendingInventoryActionStatus.Accepted : PendingInventoryActionStatus.Rejected;
            action.Revision = revision;
            Reconcile();
            return;
        }
    }

    public void BeginAuthoritativeUpdate()
    {
        if (queue.Initialized)
            authoritative.Restore(player);
    }

    public void EndAuthoritativeUpdate()
    {
        authoritative.Capture(player);
        queue.Initialized = true;
        Reconcile();
    }

    private void Reconcile()
    {
        if (!queue.Initialized)
            return;

        authoritative.Restore(player);
        DropCompleted();

        for (int i = 0; i < queue.Count; i++)
        {
            ref var action = ref pending[(queue.Start + i) % Capacity];
            if (action.Status != PendingInventoryActionStatus.Rejected)
                operations.Apply(player, action.Operation, out _);
        }
    }

    private void DropCompleted()
    {
        while (queue.Count > 0)
        {
            ref var action = ref pending[queue.Start];
            bool accepted = action.Status == PendingInventoryActionStatus.Accepted;
            bool completed = action.Status == PendingInventoryActionStatus.Rejected ||
                accepted && authoritative.Revision >= action.Revision;

            if (!completed)
                return;

            action = default;
            queue.Start = (queue.Start + 1) % Capacity;
            queue.Count--;
        }
    }

    private struct QueueState
    {
        public int Start;
        public int Count;
        public uint NextSequence;
        public bool Initialized;
    }

    private struct PendingAction
    {
        public uint Sequence;
        public InventoryOperation Operation;
        public bool Sent;
        public PendingInventoryActionStatus Status;
        public long Revision;
    }
}
