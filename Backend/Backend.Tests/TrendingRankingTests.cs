using Backend.Application.Trending;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Trending;
using Xunit;

namespace Backend.Tests;

public sealed class TrendingRankingTests
{
    private static readonly TrendingPeriod Hour = TrendingPeriod.All[0];

    [Fact]
    public void VideoUsesSmoothedGrowthAndDiscussionAndRejectsWeakOrDecliningCandidates()
    {
        Assert.Equal(0, TrendingRanking.Normalize(0, 25));
        Assert.Equal(0, TrendingRanking.Growth(0, 0, Hour));
        Assert.Equal(-.5, TrendingRanking.Signed(-3, 3));
        Assert.True(TrendingRanking.MeetsViewThreshold(8, 5, Hour));
        Assert.False(TrendingRanking.MeetsViewThreshold(8, 6, Hour));
        Assert.False(TrendingRanking.MeetsViewThreshold(4, 0, Hour));
        Assert.False(TrendingRanking.MeetsViewThreshold(100, 160, Hour));

        var oldVideo = Publication(40, 5) with { Commenters = 3 };
        var accepted = Assert.Single(TrendingSnapshotRanking.Publications(
            [oldVideo, Publication(4, 0), Publication(100, 160)], Hour));
        Assert.Equal(oldVideo.VideoId, accepted.EntityId);
        Assert.Equal(.5831198, accepted.Score, 6);
    }

    [Fact]
    public void RepeatSignalDistinguishesUnavailableFromMeasuredZero()
    {
        Assert.Null(TrendingRanking.RepeatSignal(20, 19, 9, 3));
        Assert.Null(TrendingRanking.RepeatSignal(40, 19, 10, 3));
        Assert.Equal(0, TrendingRanking.RepeatSignal(40, 20, 10, 0));
        Assert.Equal(2d / 3, TrendingRanking.RepeatSignal(40, 20, 10, 8)!.Value, 8);

        var first = Publication(35, 12) with
        {
            ContentType = (int)VideoContentType.Short, Commenters = 2,
            RawCurrentViews = 35, IdentifiedSessions = 32, KnownViewers = 20, RepeatViewers = 12
        };
        var second = first with { VideoId = Guid.NewGuid(), KnownViewers = 33, IdentifiedSessions = 34, RepeatViewers = 1 };
        var entries = TrendingSnapshotRanking.Publications([first, second], Hour).ToArray();
        Assert.All(entries, entry => Assert.Equal(TrendingType.Shorts, entry.Type));
        Assert.Equal(.501111, entries[0].Score, 6);
        Assert.Equal(.416736, entries[1].Score, 6);
    }

    [Fact]
    public void AuthorsUseSignedNetGrowthAndRejectInconsistentSubscriberCounts()
    {
        Assert.Equal(30, TrendingRanking.StartingSubscribers(36, 6));
        Assert.Null(TrendingRanking.StartingSubscribers(2, 6));
        var declining = Publication(90, 30);
        var accepted = TrendingSnapshotRanking.Authors([declining], [
            new(1, Guid.NewGuid(), 6, 36),
            new(1, Guid.NewGuid(), 50, 500050),
            new(1, declining.ChannelId, -5, 895),
            new(1, Guid.NewGuid(), 6, 2)
        ], Hour).ToArray();

        Assert.Equal(3, accepted.Length);
        Assert.Equal(.322105, accepted[0].Score, 6);
        Assert.Equal(.255612, accepted[1].Score, 6);
        Assert.Equal(.1046835, accepted[2].Score, 6);
    }

    [Fact]
    public void CategoryNeedsBreadthAndCapsContributionInBothWindows()
    {
        var viral = Publication(300, 75);
        var smaller = Publication(6, 2) with { CategoryId = viral.CategoryId };
        Assert.Empty(TrendingSnapshotRanking.Categories([viral], Hour));
        Assert.Empty(TrendingSnapshotRanking.Categories([viral, smaller with { CurrentViews = 2 }], Hour));
        var result = Assert.Single(TrendingSnapshotRanking.Categories([viral, smaller], Hour));
        Assert.Equal(36, result.CurrentViews);
        Assert.Equal(32, result.PreviousViews);
        Assert.Equal(2, result.ActivePublications);
    }

    [Fact]
    public void SortingIsDeterministicAndOmitsNonpositiveScores()
    {
        var first = new Guid("00000000-0000-0000-0000-000000000001");
        var second = new Guid("00000000-0000-0000-0000-000000000002");
        var id = Guid.NewGuid();
        var rows = TrendingSnapshotRanking.Position(id, Hour,
        [
            new TrendingEntry { EntityId = second, Score = .5, CurrentViews = 8 },
            new TrendingEntry { EntityId = Guid.NewGuid(), Score = 0 },
            new TrendingEntry { EntityId = first, Score = .5, CurrentViews = 8 },
            new TrendingEntry { EntityId = id, Score = .5, CurrentViews = 9 }
        ]).ToArray();
        Assert.Equal([id, first, second], rows.Select(row => row.EntityId));
        Assert.Equal([1, 2, 3], rows.Select(row => row.Position));
        Assert.Empty(TrendingSnapshotRanking.Publications([], Hour));
        Assert.Empty(TrendingSnapshotRanking.Authors([], [], Hour));
        Assert.Empty(TrendingSnapshotRanking.Categories([], Hour));
    }

    [Fact]
    public void CoverageUsesExactIndependentLowerBounds()
    {
        var asOf = new DateTime(2026, 12, 21, 14, 33, 25, DateTimeKind.Utc);
        var coverage = new TrendingCoverage(asOf.AddHours(-2), asOf.AddHours(-1).AddSeconds(1));
        Assert.True(coverage.For(Hour, authors: false).IsReady(asOf));
        Assert.False(coverage.For(Hour, authors: true).IsReady(asOf));
        Assert.Equal(asOf.AddSeconds(1), coverage.For(Hour, authors: true).ReadyAtUtc);
        Assert.False(new TrendingCoverage(null, null).For(Hour, authors: false).IsReady(asOf));
        Assert.False(new TrendingCoverage(asOf.AddDays(-15), null).For(Hour, authors: true).IsReady(asOf));
        Assert.Equal(asOf.AddHours(-2), Hour.PreviousStart(asOf));
        Assert.Equal(asOf.AddHours(-1), Hour.CurrentStart(asOf));
    }

    private static PublicationMetrics Publication(long current, long previous) =>
        new(1, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0, true,
            current, previous, current, 0, 0, 0, 0);
}
