namespace Craftdig;

[DimensionLoader]
public class DimensionFrontendLoader(
    DimensionEntIdxContext context,
    DimensionBlockParticleBag blockParticles,
    DimensionSectionThreads sectionThreads)
{
    public void Run(int meshPoolCount)
    {
        context.AddBag(blockParticles);
        sectionThreads.Start(meshPoolCount);
    }
}
