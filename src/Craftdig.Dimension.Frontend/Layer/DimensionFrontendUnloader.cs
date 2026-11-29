namespace Craftdig;

[DimensionLoader]
public class DimensionFrontendUnloader(DimensionSectionThreads sectionThreads, DimensionGl gl)
{
    public void Run()
    {
        sectionThreads.Stop();
        gl.Dispose();
    }
}
