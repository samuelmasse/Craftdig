namespace Craftdig;

[App]
public class AppFiles(RootFiles root, ReadOnlySpan<string> roots) : RootFiles(root, roots);
