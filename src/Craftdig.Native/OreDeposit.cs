namespace Craftdig;

public record class OreDeposit(string Name, Ent Dimension, Ent Block, Ent Resource, int Ceiling, int Attempts, float Radius);
