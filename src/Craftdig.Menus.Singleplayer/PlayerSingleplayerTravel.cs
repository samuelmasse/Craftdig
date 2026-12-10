namespace Craftdig;

[Player]
public class PlayerSingleplayerTravel(
    WorldDimensions dimensions,
    DimensionEnt dimension,
    PlayerEnt ent)
{
    private bool traveling;
    private Ent requestedTarget;

    public bool Traveling => traveling;

    public void Request() => Request(dimension.NextDevDimension);

    public void Request(Ent next)
    {
        if (next != default && next != (Ent)dimension)
            requestedTarget = next;
    }

    public bool TryTravelNow(Ent next)
    {
        if (next == default || next == (Ent)dimension)
            return false;

        var target = dimensions.Get(next);

        if (!target.Get<DimensionPlayerTravel>().ArrivalLoaded)
            return false;

        if (!dimensions.TryMovePlayer(ent.Id, dimension, next, out var body))
            return false;

        requestedTarget = default;
        traveling = true;
        target.New<DimensionSingleplayerLoadingState>().Open(body);
        return true;
    }

    public void Update()
    {
        if (requestedTarget != default)
            TryTravelNow(requestedTarget);
    }
}
