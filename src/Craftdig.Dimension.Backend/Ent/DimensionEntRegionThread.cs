namespace Craftdig;

[Dimension]
public class DimensionEntRegionThread(
    DimensionEntRegionFileHandles fileHandles,
    DimensionEntPersister entPersister) : WorldEntRegionThread(fileHandles, entPersister);
