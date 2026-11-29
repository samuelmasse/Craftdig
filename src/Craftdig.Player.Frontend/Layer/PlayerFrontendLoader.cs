namespace Craftdig;

[PlayerLoader]
public class PlayerFrontendLoader(PlayerScope player)
{
    public void Run(EntMutIdx body) => player.Add(new PlayerEnt(body));
}
