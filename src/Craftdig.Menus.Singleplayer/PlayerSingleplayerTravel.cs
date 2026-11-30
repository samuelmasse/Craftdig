namespace Craftdig;

[Player]
public class PlayerSingleplayerTravel(
    WorldDimensions dimensions,
    DimensionEnt dimension,
    PlayerEnt ent)
{
    private bool traveling;
    private bool requested;

    public bool Traveling => traveling;

    public void Request()
    {
        if (dimension.NextDevDimension != default)
            requested = true;
    }

    public void Update()
    {
        if (!requested)
            return;

        var next = dimension.NextDevDimension;
        var target = dimensions.Get(next);

        if (!target.Get<DimensionPlayerTravel>().ArrivalLoaded)
            return;

        requested = false;

        if (dimensions.TryMovePlayer(ent.Id, dimension, next, out var body))
        {
            traveling = true;
            target.New<DimensionSingleplayerLoadingState>().Open(body);
        }
    }
}
