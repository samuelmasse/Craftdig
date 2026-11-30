namespace Craftdig;

[Player]
public class PlayerTerrainRenderer(
    RootQuadIndexBuffer quadIndexBuffer,
    AppRenderDistance renderDistance,
    DimensionSharedVertexBuffer svb,
    DimensionBlockProgram blockProgram,
    DimensionChunks chunks,
    DimensionSections sections,
    PlayerGl gl)
{
    private ChunkScratch scratch = new() { Chunks = [], Dists = [] };

    public ReadOnlySpan<EntMutIdx> CollectVisibleChunks(Vec2i cloc, Vec3d pos, Frustum3 frustum)
    {
        scratch.Chunks.Clear();
        scratch.Dists.Clear();

        for (int dy = -renderDistance.Far; dy <= renderDistance.Far; dy++)
        {
            for (int dx = -renderDistance.Far; dx <= renderDistance.Far; dx++)
            {
                var ncloc = cloc + (dx, dy);
                var delta = Vec2i.Abs(cloc - ncloc);

                if (delta.X + delta.Y > renderDistance.Far || !chunks.TryGet(ncloc, out var chunk))
                    continue;

                var colMin = (Vec3)(new Vec3i(ncloc.X, ncloc.Y, 0).Swizzle() * SectionSize - pos);
                var colMax = colMin + (SectionSize, HeightSize, SectionSize);

                if (!frustum.Intersects(new Box3(colMin, colMax)))
                    continue;

                float colCenterX = colMin.X + (SectionSize / 2f);
                float colCenterZ = colMin.Z + (SectionSize / 2f);
                scratch.Chunks.Add(chunk);
                scratch.Dists.Add(colCenterX * colCenterX + colCenterZ * colCenterZ);
            }
        }

        var chunksSpan = CollectionsMarshal.AsSpan(scratch.Chunks);
        CollectionsMarshal.AsSpan(scratch.Dists).Sort(chunksSpan);
        return chunksSpan;
    }

    public void DrawSections(ReadOnlySpan<EntMutIdx> visibleChunks, Vec3d pos, Frustum3 frustum)
    {
        foreach (var chunk in visibleChunks)
            DrawChunkSections(chunk, pos, frustum);
    }

    private void DrawChunkSections(Ent chunk, Vec3d pos, Frustum3 frustum)
    {
        uint rendered = chunk.Rendered;

        if (rendered == 0)
            return;

        int closest = Math.Clamp((int)MathF.Round((float)pos.Y / SectionSize), 0, SectionHeight - 1);
        int up = closest;
        int down = closest - 1;

        while (up < SectionHeight || down >= 0)
        {
            int z = NextSectionLayer(ref up, ref down, (float)pos.Y / SectionSize);

            if ((rendered & (1u << z)) == 0)
                continue;

            var nsloc = new Vec3i(chunk.Cloc.X, chunk.Cloc.Y, z);

            if (!sections.TryGet(nsloc, out var section) || section.TerrainMesh.Count <= 0)
                continue;

            var offset = (Vec3)(nsloc.Swizzle() * SectionSize - pos);

            if (!frustum.Intersects(new Box3(offset, offset + new Vec3(SectionSize))))
                continue;

            blockProgram.Offset = offset;
            var mesh = section.TerrainMesh;
            int addr = (int)svb.Addr(mesh.Alloc);

            gl.DrawElementsBaseVertex(
                GlPrimitiveType.Triangles,
                quadIndexBuffer.IndexCount(mesh.Count),
                GlDrawElementsType.UnsignedInt,
                0,
                addr / BlockVertex.Size);
        }
    }

    private static int NextSectionLayer(ref int up, ref int down, float cameraSectionY)
    {
        if (up >= SectionHeight)
            return down--;
        if (down < 0)
            return up++;

        float distUp = MathF.Abs(up - cameraSectionY);
        float distDown = MathF.Abs(down - cameraSectionY);
        return distUp < distDown ? up++ : down--;
    }

    private struct ChunkScratch
    {
        public List<EntMutIdx> Chunks;
        public List<float> Dists;
    }
}
