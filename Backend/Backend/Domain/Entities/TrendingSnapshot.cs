namespace Backend.Domain.Entities;

public sealed class TrendingSnapshot
{
    public Guid Id { get; set; }
    public DateTime AsOfUtc { get; set; }
    public DateTime? ViewsAvailableSinceUtc { get; set; }
    public DateTime? SubscriptionsAvailableSinceUtc { get; set; }
}
