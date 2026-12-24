namespace Backend.Application.Trending;

internal sealed record TrendingPeriod(
    string Key, int Hours, int MinimumViews, int MinimumGrowth, int ActivityScale,
    int MinimumSubscribers, int SubscriberScale, double SubscriberRatio,
    int CategoryViewCap, int BreadthThreshold, int BreadthScale)
{
    internal static readonly IReadOnlyList<TrendingPeriod> All =
    [
        new("60m", 1, 8, 3, 25, 2, 3, .02, 30, 4, 3),
        new("24h", 24, 30, 10, 100, 5, 12, .04, 120, 12, 5),
        new("7d", 168, 80, 25, 320, 12, 35, .08, 350, 30, 8)
    ];

    internal static TrendingPeriod? Find(string key) => All.FirstOrDefault(period => period.Key == key);
    internal DateTime CurrentStart(DateTime asOfUtc) => asOfUtc.AddHours(-Hours);
    internal DateTime PreviousStart(DateTime asOfUtc) => asOfUtc.AddHours(-2 * Hours);
}

internal sealed record TrendingWeights(
    double CommentDensityScale = .05, int MinimumRepeatViewers = 10,
    double MinimumIdentifiedShare = .5, int RepeatAudiencePrior = 10,
    double RepeatScale = .20, int SubscriberAudiencePrior = 50);
