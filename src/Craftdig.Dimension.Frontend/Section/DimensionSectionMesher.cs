namespace Craftdig;

[Dimension]
public class DimensionSectionMesher(RootCube cube, DimensionBlocks blocks, DimensionLights lights)
{
    private const int SampleSize = SectionSize + 2;
    private const int SampleArea = SampleSize * SampleSize;

    public void Render(List<BlockVertex> vertices, Vec3i sloc, SectionThreadSamples samples)
    {
        var origin = sloc * SectionSize;
        var blockSamples = samples.Blocks;
        var lightSamples = samples.Lights;

        CacheSamples(origin, blockSamples, lightSamples);

        for (int z = 0; z < SectionSize; z++)
        {
            for (int y = 0; y < SectionSize; y++)
            {
                for (int x = 0; x < SectionSize; x++)
                    RenderBlock(vertices, new(x, y, z), blockSamples, lightSamples);
            }
        }
    }

    private void CacheSamples(Vec3i origin, Ent[] blockSamples, LightLevels[] lightSamples)
    {
        for (int z = -1; z <= SectionSize; z++)
        {
            for (int y = -1; y <= SectionSize; y++)
            {
                for (int x = -1; x <= SectionSize; x++)
                {
                    int index = SampleIndex(x, y, z);
                    var loc = origin + (x, y, z);
                    blocks.TryGet(loc, out blockSamples[index]);
                    lights.TryGet(loc, out lightSamples[index]);
                }
            }
        }
    }

    private void RenderBlock(
        List<BlockVertex> vertices,
        Vec3i pos,
        Ent[] blockSamples,
        LightLevels[] lightSamples)
    {
        int index = SampleIndex(pos.X, pos.Y, pos.Z);
        var block = blockSamples[index];

        if (!block.IsSolid)
        {
            if (block.Attachment is { } attachment)
                RenderTorch(vertices, new(pos.X, pos.Z, pos.Y), attachment.Normal, block.Faces.Front, lightSamples[index]);

            return;
        }

        var faces = block.Faces;

        if (!Occludes(blockSamples, new(pos.X, pos.Y + 1, pos.Z)))
            AddQuad(vertices, blockSamples, lightSamples, pos, new(cube.Front.Quad, 0.8f, faces.Front, (0, 1, 0), (0, 0, 1), (1, 0, 0)));
        if (!Occludes(blockSamples, new(pos.X, pos.Y - 1, pos.Z)))
            AddQuad(vertices, blockSamples, lightSamples, pos, new(cube.Back.Quad, 0.8f, faces.Back, (0, -1, 0), (0, 0, 1), (-1, 0, 0)));
        if (!Occludes(blockSamples, new(pos.X - 1, pos.Y, pos.Z)))
            AddQuad(vertices, blockSamples, lightSamples, pos, new(cube.Left.Quad, 0.6f, faces.Left, (-1, 0, 0), (0, 0, 1), (0, 1, 0)));
        if (!Occludes(blockSamples, new(pos.X + 1, pos.Y, pos.Z)))
            AddQuad(vertices, blockSamples, lightSamples, pos, new(cube.Right.Quad, 0.6f, faces.Right, (1, 0, 0), (0, 0, 1), (0, -1, 0)));
        if (!Occludes(blockSamples, new(pos.X, pos.Y, pos.Z + 1)))
            AddQuad(vertices, blockSamples, lightSamples, pos, new(cube.Top.Quad, 1f, faces.Top, (0, 0, 1), (0, -1, 0), (1, 0, 0)));
        if (!Occludes(blockSamples, new(pos.X, pos.Y, pos.Z - 1)))
            AddQuad(vertices, blockSamples, lightSamples, pos, new(cube.Bottom.Quad, 0.5f, faces.Bottom, (0, 0, -1), (0, 1, 0), (1, 0, 0)));
    }

    private static void AddQuad(
        List<BlockVertex> vertices,
        Ent[] blockSamples,
        LightLevels[] lightSamples,
        Vec3i pos,
        in FaceSpec face)
    {
        var rloc = new Vec3i(pos.X, pos.Z, pos.Y);
        var outside = pos + face.Normal;
        var centerLight = lightSamples[SampleIndex(outside.X, outside.Y, outside.Z)];
        var (topLeft, topLeftAo) = CreateVertex(
            blockSamples, lightSamples, rloc, outside, centerLight, face, face.Quad.TopLeft, 1, -1, (0, 1, face.Texture));
        var (topRight, topRightAo) = CreateVertex(
            blockSamples, lightSamples, rloc, outside, centerLight, face, face.Quad.TopRight, 1, 1, (1, 1, face.Texture));
        var (bottomLeft, bottomLeftAo) = CreateVertex(
            blockSamples, lightSamples, rloc, outside, centerLight, face, face.Quad.BottomLeft, -1, -1, (0, 0, face.Texture));
        var (bottomRight, bottomRightAo) = CreateVertex(
            blockSamples, lightSamples, rloc, outside, centerLight, face, face.Quad.BottomRight, -1, 1, (1, 0, face.Texture));

        if (topLeftAo + bottomRightAo > topRightAo + bottomLeftAo)
        {
            vertices.Add(bottomLeft);
            vertices.Add(topLeft);
            vertices.Add(bottomRight);
            vertices.Add(topRight);
        }
        else
        {
            vertices.Add(topLeft);
            vertices.Add(topRight);
            vertices.Add(bottomLeft);
            vertices.Add(bottomRight);
        }
    }

    private static (BlockVertex Vertex, int AmbientOcclusion) CreateVertex(
        Ent[] blockSamples,
        LightLevels[] lightSamples,
        Vec3i rloc,
        Vec3i outside,
        LightLevels centerLight,
        in FaceSpec face,
        Vec3 position,
        int upSign,
        int rightSign,
        Vec3 texCoord)
    {
        var upLoc = outside + face.Up * upSign;
        var rightLoc = outside + face.Right * rightSign;
        var cornerLoc = upLoc + face.Right * rightSign;
        bool upOccludes = Occludes(blockSamples, upLoc);
        bool rightOccludes = Occludes(blockSamples, rightLoc);
        bool cornerOccludes = Occludes(blockSamples, cornerLoc);

        var upLight = upOccludes ? centerLight : lightSamples[SampleIndex(upLoc.X, upLoc.Y, upLoc.Z)];
        var rightLight = rightOccludes ? centerLight : lightSamples[SampleIndex(rightLoc.X, rightLoc.Y, rightLoc.Z)];
        var cornerLight = cornerOccludes || upOccludes && rightOccludes
            ? centerLight
            : lightSamples[SampleIndex(cornerLoc.X, cornerLoc.Y, cornerLoc.Z)];
        int ambientOcclusion = upOccludes && rightOccludes
            ? 0
            : 3 - (upOccludes ? 1 : 0) - (rightOccludes ? 1 : 0) - (cornerOccludes ? 1 : 0);
        float ambientFactor = ambientOcclusion switch
        {
            3 => 1f,
            2 => 0.8f,
            1 => 0.65f,
            _ => 0.5f
        };

        float sky = (centerLight.Sky + upLight.Sky + rightLight.Sky + cornerLight.Sky) / (LightLevel.Max * 4f);
        float blockLight = (centerLight.Block + upLight.Block + rightLight.Block + cornerLight.Block) / (LightLevel.Max * 4f);
        return (new(position + rloc, (face.Shadow * ambientFactor, sky, blockLight), texCoord), ambientOcclusion);
    }

    private void RenderTorch(List<BlockVertex> vertices, Vec3 origin, Vec3i normal, int texture, LightLevels light)
    {
        const float radius = 1f / 16;
        const float left = 7f / 16;
        const float right = 9f / 16;
        var horizontal = new Vec3((Vec2)normal.Xy, 0);
        var localFoot = new Vec3(0.5f, 0.5f, normal.Z == 0 ? 0.25f : 0) - horizontal * (0.5f - radius);
        var localStem = horizontal * 0.25f + new Vec3(0, 0, 10f / 16);
        var foot = origin + localFoot.Swizzle();
        var stem = localStem.Swizzle();

        foreach (var face in cube.Faces)
        {
            var quad = face.Quad;
            float bottom = face.Normal.Y > 0 ? 8f / 16 : 0;
            float top = face.Normal.Y < 0 ? 2f / 16 : 10f / 16;
            float shade = face.Normal.Y > 0 ? 1 : face.Normal.X != 0 ? 0.8f : 0.9f;
            var lighting = new Vec3(shade, light.Sky / (float)LightLevel.Max, light.Block / (float)LightLevel.Max);
            Add(quad.TopLeft, left, top);
            Add(quad.TopRight, right, top);
            Add(quad.BottomLeft, left, bottom);
            Add(quad.BottomRight, right, bottom);

            void Add(Vec3 corner, float u, float v)
            {
                var across = new Vec3(corner.X - 0.5f, 0, corner.Z - 0.5f) * (2 * radius);
                vertices.Add(new(foot + stem * corner.Y + across, lighting, (u, v, texture)));
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Occludes(Ent[] blockSamples, Vec3i sample) =>
        blockSamples[SampleIndex(sample.X, sample.Y, sample.Z)].LightOpacity >= LightLevel.Max;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int SampleIndex(int x, int y, int z) =>
        x + 1 + (y + 1) * SampleSize + (z + 1) * SampleArea;

    private readonly record struct FaceSpec(
        Quad3 Quad,
        float Shadow,
        int Texture,
        Vec3i Normal,
        Vec3i Up,
        Vec3i Right);
}
