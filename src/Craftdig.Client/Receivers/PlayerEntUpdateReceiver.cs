namespace Craftdig;

[Player]
public class PlayerEntUpdateReceiver(PlayerEntUpdateQueue updates)
{
    public void Receive(EntUpdateCommand command, ReadOnlySpan<byte> data) =>
        updates.Enqueue(command, data);
}
