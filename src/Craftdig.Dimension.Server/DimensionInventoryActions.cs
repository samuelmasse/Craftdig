namespace Craftdig;

[Dimension]
public class DimensionInventoryActions(DimensionInventoryBackend inventory)
{
    public void Apply(NetSocket socket, InventoryActionCommand command)
    {
        if (command.Sequence == socket.LastInventoryActionSequence)
        {
            socket.Send(new InventoryActionResultCommand(
                command.Sequence,
                socket.LastInventoryActionStatus,
                socket.LastInventoryActionRevision));
            return;
        }

        if (command.Sequence != socket.LastInventoryActionSequence + 1)
        {
            socket.Disconnect();
            return;
        }

        var player = socket.SocketPlayer;
        var result = inventory.Apply(player, command.Operation);

        var status = result == InventoryApplyResult.Rejected
            ? InventoryActionStatus.Rejected
            : InventoryActionStatus.Accepted;
        socket.LastInventoryActionSequence = command.Sequence;
        socket.LastInventoryActionStatus = status;
        socket.LastInventoryActionRevision = player.InventoryRevision;
        socket.Send(new InventoryActionResultCommand(command.Sequence, status, player.InventoryRevision));
    }
}
