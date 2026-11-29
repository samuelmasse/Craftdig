namespace Craftdig;

public record class OreDeposit(string Name, EntMut Block, EntMut Resource, int Ceiling, int Attempts, float Radius);
