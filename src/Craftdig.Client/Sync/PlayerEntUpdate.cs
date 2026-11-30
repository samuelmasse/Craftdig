namespace Craftdig;

public readonly record struct PlayerEntUpdate(
    EntUpdateCommand Command,
    byte[] Buffer,
    int Length);
