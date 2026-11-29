namespace Craftdig;

public readonly record struct ChunkThreadOutput(ChunkBlocks Blocks, Vec2i Cloc, uint MissingSections, ChunkLight Light);
