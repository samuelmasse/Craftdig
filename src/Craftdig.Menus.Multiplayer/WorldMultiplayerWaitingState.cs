namespace Craftdig;

[World]
public class WorldMultiplayerWaitingState(
    RootBackbuffer backbuffer,
    AppMenuVisibility visibility,
    AppStyle style,
    WorldMultiplayerSession session) : State
{
    private EntMut root;

    public override void Load() =>
        root = Node(visibility.Root).Mutate(style.Label).AlignmentV(Alignment.Center).TextV("Joining dimension...");

    public override void Frame(double time) => session.UpdateView();
    public override void Render() => backbuffer.Clear();
    public override void Unload() => NodesRemove(visibility.Root, root);
}
