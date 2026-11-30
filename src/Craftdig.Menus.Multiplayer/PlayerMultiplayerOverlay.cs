namespace Craftdig;

[Player]
public class PlayerMultiplayerOverlay(
    RootKeyboard keyboard,
    WorldIdentityCache identityCache,
    PlayerMultiplayerDebugMenu debugMenu,
    PlayerMultiplayerRosterMenu rosterMenu,
    PlayerMultiplayerNameplates nameplates)
{
    public void Attach(EntMut overlay)
    {
        Node(overlay).Mutate(debugMenu.Create);
        Node(overlay).Mutate(rosterMenu.Create);
    }

    public void Unload() => identityCache.SetPlayerListOpen(false);

    public void Update(bool playing) =>
        identityCache.SetPlayerListOpen(playing && keyboard.IsKeyDown(Keys.Tab));

    public void Draw(bool showNameplates)
    {
        if (showNameplates)
            nameplates.Draw();
    }
}
