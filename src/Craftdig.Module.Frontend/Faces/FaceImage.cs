namespace Craftdig;

public readonly record struct FaceImage(string File, string? Palette, string? Background)
{
    public FaceImage(string file, string? palette) : this(file, palette, null)
    {
    }

    public static implicit operator FaceImage(string file) => new(file, null, null);
}
