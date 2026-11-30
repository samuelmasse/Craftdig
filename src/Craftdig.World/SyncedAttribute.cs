namespace Craftdig;

[AttributeUsage(AttributeTargets.Property)]
public class SyncedAttribute(EntSyncAudience audience, int maximumCount) : Attribute
{
    public EntSyncAudience Audience => audience;
    public int MaximumCount => maximumCount;

    public SyncedAttribute() : this(EntSyncAudience.Everyone, 0) { }

    public SyncedAttribute(EntSyncAudience audience) : this(audience, 0) { }
}
