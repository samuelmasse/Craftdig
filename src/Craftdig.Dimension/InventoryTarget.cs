namespace Craftdig;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct InventoryTarget(Vec3i Location, Vec3 Direction);
