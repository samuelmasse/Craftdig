namespace Craftdig;

public readonly record struct ChunkThreadInput(ChunkBlocks Blocks, Vec2i Cloc, uint MissingSections);
