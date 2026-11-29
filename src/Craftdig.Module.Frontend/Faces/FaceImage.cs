namespace Craftdig;

public readonly record struct FaceImage(string File, string? Palette, string? Background = null)
{
    public static implicit operator FaceImage(string file) => new(file, null);
}
