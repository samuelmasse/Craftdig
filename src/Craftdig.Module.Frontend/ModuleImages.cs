namespace Craftdig;

[Module]
public class ModuleImages(RootPngs pngs, ModuleFiles files)
{
    private readonly Dictionary<FaceImage, ImageData> images = [];

    public ImageData this[FaceImage source]
    {
        get
        {
            if (!images.TryGetValue(source, out var image))
            {
                image = source.Palette is { } palette ? Recolor(this[source.File], this[palette]) : Read(source.File);
                images.Add(source, image);
            }

            return image;
        }
    }

    private ImageData Read(string file)
    {
        using var stream = files.OpenRead(Path.Combine("Textures", file) + ".png");
        return pngs.Read(stream);
    }

    private static ImageData Recolor(ImageData template, ImageData palette)
    {
        var colors = palette.Pixels.Span;
        var pixels = template.Pixels.ToArray();

        for (int i = 0; i < pixels.Length; i++)
        {
            var pixel = pixels[i];

            if (pixel.W == 0)
                continue;

            // Grayscale runs from the first palette swatch at black to the last at white.
            var color = colors[(pixel.X * (colors.Length - 1) + 127) / 255];
            pixels[i] = new(color.X, color.Y, color.Z, pixel.W);
        }

        return new(template.Size, pixels);
    }
}
