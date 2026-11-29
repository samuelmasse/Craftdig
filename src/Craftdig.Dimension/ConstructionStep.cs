namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ConstructionStep
{
    public ConstructionAction Action;
}

public enum ConstructionAction : byte
{
    None,
    Place,
    Remove
}
