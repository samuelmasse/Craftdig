namespace Craftdig;

public readonly struct BlockAttachmentVariants(Ent top, Ent bottom, Ent east, Ent west, Ent north, Ent south)
{
    public bool TryGet(Vec3i normal, out Ent variant)
    {
        variant = normal switch
        {
            (0, 0, 1) => top,
            (0, 0, -1) => bottom,
            (1, 0, 0) => east,
            (-1, 0, 0) => west,
            (0, 1, 0) => north,
            (0, -1, 0) => south,
            _ => default
        };

        return variant != default;
    }

    public Enumerator GetEnumerator() => new(this);

    private Ent At(int index) => index switch
    {
        0 => top,
        1 => bottom,
        2 => east,
        3 => west,
        4 => north,
        _ => south,
    };

    public struct Enumerator(BlockAttachmentVariants variants)
    {
        private int index = -1;

        public readonly Ent Current => variants.At(index);

        public bool MoveNext()
        {
            while (++index < 6)
            {
                if (variants.At(index) != default)
                    return true;
            }

            return false;
        }
    }
}
