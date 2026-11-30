namespace Craftdig;

[Dimension]
public class DimensionInventoryActions(DimensionInventoryBackend inventory)
{
    public void Apply(NetSocket socket, InventoryActionCommand command)
    {
        var worldState = socket.WorldState;

        if (command.Sequence == worldState.LastInventoryActionSequence)
        {
            socket.Send(new InventoryActionResultCommand(
                command.Sequence,
                worldState.LastInventoryActionStatus,
                worldState.LastInventoryActionRevision));
            return;
        }

        if (command.Sequence != worldState.LastInventoryActionSequence + 1)
        {
            socket.Disconnect();
            return;
        }

        var player = socket.DimensionState.Player;
        var result = inventory.Apply(player, command.Operation);

        var status = result == InventoryApplyResult.Rejected
            ? InventoryActionStatus.Rejected
            : InventoryActionStatus.Accepted;
        worldState.LastInventoryActionSequence = command.Sequence;
        worldState.LastInventoryActionStatus = status;
        worldState.LastInventoryActionRevision = player.InventoryRevision;
        socket.Send(new InventoryActionResultCommand(command.Sequence, status, player.InventoryRevision));
    }
}
