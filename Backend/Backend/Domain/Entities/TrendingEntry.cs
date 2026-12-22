using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public sealed class TrendingEntry
{
    public Guid SnapshotId { get; set; }
    public int PeriodHours { get; set; }
    public TrendingType Type { get; set; }
    public int Position { get; set; }
    public Guid EntityId { get; set; }
    public double Score { get; set; }
    public long CurrentViews { get; set; }
    public long PreviousViews { get; set; }
    public long? Commenters { get; set; }
    public double? RepeatSignal { get; set; }
    public long? NetSubscribers { get; set; }
    public long? StartingSubscribers { get; set; }
    public int? ActivePublications { get; set; }
}
