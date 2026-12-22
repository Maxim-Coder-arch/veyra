namespace Backend.Application.Trending;

internal static class TrendingRanking
{
    private static readonly TrendingWeights Weights = new();

    internal static double Normalize(double value, double scale) => value / (value + scale);

    internal static double Growth(long current, long previous, TrendingPeriod period) =>
        (current - (double)previous) / (current + (double)previous + 2 * period.MinimumViews);

    internal static double Signed(double value, double scale) => value / (Math.Abs(value) + scale);

    internal static bool MeetsViewThreshold(long current, long previous, TrendingPeriod period) =>
        current >= period.MinimumViews && current - previous >= period.MinimumGrowth;

    internal static double Video(long current, long previous, long commenters, TrendingPeriod period) =>
        .45 * Growth(current, previous, period) + .45 * Normalize(current, period.ActivityScale) +
        .10 * Engagement(current, commenters, period);

    internal static double? RepeatSignal(long raw, long identifiedSessions, long viewers, long repeatViewers) =>
        viewers >= Weights.MinimumRepeatViewers && identifiedSessions >= Weights.MinimumIdentifiedShare * raw
            ? Normalize(repeatViewers / ((double)viewers + Weights.RepeatAudiencePrior), Weights.RepeatScale)
            : null;

    internal static double Short(long current, long previous, long commenters, double? repeatSignal, TrendingPeriod period) =>
        .40 * Normalize(current, period.ActivityScale) + .35 * Growth(current, previous, period) +
        .15 * (repeatSignal ?? 0) + .10 * Engagement(current, commenters, period);

    internal static long? StartingSubscribers(long active, long change) =>
        active >= 0 && active - change >= 0 ? active - change : null;

    internal static double Author(long current, long previous, long change, long startingSubscribers, TrendingPeriod period)
    {
        var subscriberSignal = .60 * Signed(change, period.SubscriberScale) +
            .40 * Signed(change, period.SubscriberRatio * (startingSubscribers + (double)Weights.SubscriberAudiencePrior));
        return .45 * subscriberSignal + .35 * Growth(current, previous, period) +
            .20 * Normalize(current, period.ActivityScale);
    }

    internal static double Category(long current, long previous, int breadth, TrendingPeriod period) =>
        .40 * Growth(current, previous, period) + .35 * Normalize(current, period.ActivityScale) +
        .25 * Normalize(breadth, period.BreadthScale);

    private static double Engagement(long current, long commenters, TrendingPeriod period) =>
        Normalize(commenters / (current + (double)period.ActivityScale), Weights.CommentDensityScale);
}
