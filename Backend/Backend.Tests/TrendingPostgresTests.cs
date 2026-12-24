using System.Data;
using System.Net;
using System.Net.Http.Json;
using Backend.Application.Contracts.Trending;
using Backend.Application.Trending;
using Backend.Controllers;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Trending;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace Backend.Tests;

public sealed class TrendingPostgresTests
{
    [PostgresFact]
    public async Task AggregatesExactQualificationWindowsAndCapsEachViewerNamespace()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        await using var db = test.Open();
        var asOf = new DateTime(2026, 12, 21, 14, 33, 25, DateTimeKind.Utc);
        var author = User();
        var viewer = User();
        var deletedCommenter = User();
        var boundaryCommenter = User();
        var video = Video(author, Category(), asOf);
        video.ContentType = VideoContentType.Short;
        var otherCategory = Category();
        db.Add(otherCategory);
        db.AddRange(author, viewer, deletedCommenter, boundaryCommenter, video);

        for (var index = 0; index < 5; index++)
        {
            db.Add(View(video.Id, asOf.AddHours(-1), user: viewer.Id)); // Exact start of current.
            db.Add(View(video.Id, asOf.AddMinutes(-30), anonymous: viewer.Id)); // Same UUID, different namespace.
            db.Add(View(video.Id, asOf.AddHours(-2), user: viewer.Id)); // Exact start of previous.
        }

        db.AddRange(
            View(video.Id, asOf.AddHours(-1).AddSeconds(-1)),
            View(video.Id, asOf.AddMinutes(-10)),
            View(video.Id, asOf.AddMinutes(-9), user: author.Id),
            View(video.Id, asOf), // Exact end.
            View(video.Id, asOf.AddHours(-2).AddSeconds(-1)),
            View(video.Id, asOf.AddMinutes(-9), qualified: false));
        // Identified records without a playback session count for Q but not for K/U/R.
        var noSession = View(video.Id, asOf.AddMinutes(-10), anonymous: Guid.NewGuid());
        noSession.SessionId = null;
        db.Add(noSession);
        db.AddRange(
            Comment(video.Id, viewer.Id, asOf.AddMinutes(-30)),
            Comment(video.Id, viewer.Id, asOf.AddMinutes(-20)),
            Comment(video.Id, author.Id, asOf.AddMinutes(-10)),
            Comment(video.Id, deletedCommenter.Id, asOf.AddMinutes(-5), deleted: true),
            Comment(video.Id, boundaryCommenter.Id, asOf));
        await db.SaveChangesAsync();

        var results = await new TrendingMetrics(db).PublicationsAsync(asOf, [1, 24], default);
        var hour = Assert.Single(results, row => row.PeriodHours == 1);
        Assert.Equal(8, hour.CurrentViews);
        Assert.Equal(4, hour.PreviousViews);
        Assert.Equal(12, hour.RawCurrentViews);
        Assert.Equal(10, hour.IdentifiedSessions);
        Assert.Equal(2, hour.KnownViewers);
        Assert.Equal(2, hour.RepeatViewers);
        Assert.Equal(1, hour.Commenters);
        Assert.Equal(0, Assert.Single(results, row => row.PeriodHours == 24).PreviousViews);

        video.CategoryId = otherCategory.Id;
        await db.SaveChangesAsync();
        var moved = Assert.Single(await new TrendingMetrics(db).PublicationsAsync(asOf, [1], default));
        Assert.Equal(otherCategory.Id, moved.CategoryId);
        Assert.Equal(4, moved.PreviousViews);
    }

    [PostgresFact]
    public async Task SubscriptionTotalsIncludeErasedUsersAndReverseEventsAtOrAfterAsOf()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        await using var db = test.Open();
        var asOf = new DateTime(2026, 12, 21, 14, 33, 25, DateTimeKind.Utc);
        var owner = User();
        var current = User();
        var after = User();
        var video = Video(owner, Category(), asOf);
        db.AddRange(owner, current, after, video,
            new ChannelSubscription { UserId = current.Id, ChannelId = owner.Channel.Id },
            new ChannelSubscription { UserId = after.Id, ChannelId = owner.Channel.Id },
            Subscription(owner.Channel.Id, asOf.AddHours(-1), ChannelSubscriptionEventType.Subscribe, current.Id),
            Subscription(owner.Channel.Id, asOf.AddMinutes(-30), ChannelSubscriptionEventType.Unsubscribe),
            Subscription(owner.Channel.Id, asOf, ChannelSubscriptionEventType.Subscribe, after.Id));
        await db.SaveChangesAsync();

        var results = await new TrendingMetrics(db).SubscribersAsync(asOf, [1], [owner.Channel.Id], default);
        var row = Assert.Single(results);
        Assert.Equal(0, row.NetSubscribers);
        Assert.Equal(1, row.ActiveSubscribers);
        Assert.Equal(1, TrendingRanking.StartingSubscribers(row.ActiveSubscribers, row.NetSubscribers));
    }

    [PostgresFact]
    public async Task OverviewAndCursorKeepOneSnapshotAndCheckCurrentPublicAccess()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        var settings = CoveredSettings();
        await using var app = await StartApiAsync(test, settings);
        using var client = app.GetTestClient();
        var pending = await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m");
        Assert.Equal("warming_up", pending!.Videos.Status);
        Assert.Null(pending.SnapshotId);
        Assert.NotNull(pending.Videos.ReadyAtUtc);

        await using var db = test.Open();
        var now = DateTime.UtcNow;
        var category = Category();
        var videos = Enumerable.Range(0, 24).Select(_ => Video(User(), category, now)).ToArray();
        db.AddRange(videos);
        var old = Snapshot(settings, now.AddMinutes(-7));
        db.Add(old);
        db.TrendingEntries.AddRange(videos.Select((video, index) => Entry(old, video, index + 1)));
        await db.SaveChangesAsync();

        var overview = await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m");
        Assert.Equal(old.Id, overview!.SnapshotId);
        Assert.Equal(4, overview.Videos.Items.Count);
        Assert.All(overview.Videos.Items, item => Assert.NotNull(item.Video));
        Assert.True(overview.Videos.HasMore);
        Assert.Equal("ready", overview.Shorts.Status);
        Assert.Empty(overview.Shorts.Items);
        Assert.Empty(overview.Authors.Items);
        Assert.Empty(overview.Categories.Items);
        Assert.All(new[] { overview.Videos, overview.Shorts, overview.Authors, overview.Categories },
            lane => Assert.Equal(overview.AsOfUtc, lane.AsOfUtc));

        var next = overview.Videos.NextCursor;
        Assert.NotNull(next);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/trending?period=1h")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/trending/other")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/trending/videos?cursor=???")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/trending/videos?cursor=")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/trending/shorts?period=60m&cursor={next}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/trending/videos?period=7d&cursor={next}")).StatusCode);
        var invalidPosition = TrendingCursor.Encode(old.Id, 999, TrendingPeriod.All[0], TrendingType.Videos);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(
            $"/api/trending/videos?period=60m&cursor={invalidPosition}")).StatusCode);

        videos[8].Visibility = VideoVisibility.Private;
        db.Videos.Remove(videos[9]);
        videos[10].Author!.Status = UserStatus.Banned;
        videos[11].Author!.PrivacySettings = new UserPrivacySettings { IsProfilePublic = false };
        db.AddRange(Enumerable.Range(0, 8).Select(_ => View(videos[12].Id, now.AddMinutes(-5))));
        await db.SaveChangesAsync();

        await using var publishingDb = test.Open();
        Assert.True(await Publisher(publishingDb, settings).PublishAsync(default));
        var fresh = await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m");
        Assert.NotEqual(old.Id, fresh!.SnapshotId);
        Assert.Equal(videos[12].Id, Assert.Single(fresh.Videos.Items).EntityId);

        var continuation = await client.GetFromJsonAsync<TrendingPageResponse>($"/api/trending/videos?period=60m&cursor={next}");
        Assert.Equal(old.Id, continuation!.SnapshotId);
        Assert.Equal(videos.Skip(4).Take(4).Concat(videos.Skip(12)).Select(video => video.Id),
            continuation.Items.Select(row => row.EntityId));
        Assert.False(continuation.HasMore);
        Assert.Null(continuation.NextCursor);

        db.TrendingSnapshots.Remove(old);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Gone, (await client.GetAsync($"/api/trending/videos?period=60m&cursor={next}")).StatusCode);
    }

    [PostgresFact]
    public async Task OneCyclePublishesAllFourLanesAndChecksTheirCurrentAvailability()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        var settings = CoveredSettings();
        await using var db = test.Open();
        var now = DateTime.UtcNow;
        var owner = User();
        var subscriber = User();
        var category = Category();
        var video = Video(owner, category, now);
        var shortVideo = Video(owner, category, now);
        shortVideo.ContentType = VideoContentType.Short;
        db.AddRange(owner, subscriber, video, shortVideo,
            new ChannelSubscription { UserId = subscriber.Id, ChannelId = owner.Channel.Id },
            Subscription(owner.Channel.Id, now.AddMinutes(-10), ChannelSubscriptionEventType.Subscribe, subscriber.Id));
        db.AddRange(Enumerable.Range(0, 9).SelectMany(_ => new[]
        {
            View(video.Id, now.AddMinutes(-5)),
            View(shortVideo.Id, now.AddMinutes(-4))
        }));
        await db.SaveChangesAsync();

        Assert.True(await Publisher(db, settings).PublishAsync(default));
        await using var app = await StartApiAsync(test, settings);
        using var client = app.GetTestClient();
        var overview = await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m");
        Assert.Equal(video.Id, Assert.Single(overview!.Videos.Items).Video!.VideoId);
        Assert.Equal(shortVideo.Id, Assert.Single(overview.Shorts.Items).Video!.VideoId);
        var author = Assert.Single(overview.Authors.Items);
        Assert.Equal(owner.Channel.Id, author.Channel!.Id);
        Assert.Equal(1, author.NetSubscribers);
        Assert.Equal(0, author.StartingSubscribers);
        var categoryEntry = Assert.Single(overview.Categories.Items);
        Assert.Equal(category.Id, categoryEntry.Category!.Id);
        Assert.Equal(2, categoryEntry.ActivePublications);

        var storedOwner = await db.User.SingleAsync(user => user.Id == owner.Id);
        storedOwner.PrivacySettings = new UserPrivacySettings { IsProfilePublic = false };
        await db.SaveChangesAsync();
        var hidden = await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m");
        Assert.Equal(overview.SnapshotId, hidden!.SnapshotId);
        Assert.All(new[] { hidden.Videos, hidden.Shorts, hidden.Authors, hidden.Categories },
            lane => Assert.Empty(lane.Items));
    }

    [PostgresFact]
    public async Task OverviewKeepsLaneLimitsAndHydratesOnlyPublicPublications()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        var settings = CoveredSettings();
        await using var db = test.Open();
        var now = DateTime.UtcNow;
        var snapshot = Snapshot(settings, now.AddMinutes(-1));
        var categories = Enumerable.Range(0, 5).Select(_ => Category()).ToArray();
        var owners = Enumerable.Range(0, 5).Select(_ => User()).ToArray();
        var regular = Enumerable.Range(0, 5).Select(index => Video(owners[index], categories[index], now)).ToArray();
        var shorts = Enumerable.Range(0, 8).Select(index =>
        {
            var shortVideo = Video(owners[index % 5], categories[index % 5], now);
            shortVideo.ContentType = VideoContentType.Short;
            return shortVideo;
        }).ToArray();
        var lowerCategoryRank = Video(owners[1], categories[0], now);
        var secondCategoryRank = Video(owners[2], categories[0], now);
        var hiddenTopRank = Video(owners[3], categories[0], now);
        hiddenTopRank.Visibility = VideoVisibility.Private;
        var newest = Video(owners[0], categories[1], now);
        newest.PublishedAt = now.AddMinutes(-10);
        var newerPrivate = Video(owners[0], categories[1], now);
        newerPrivate.PublishedAt = now.AddMinutes(-5);
        newerPrivate.Visibility = VideoVisibility.Unlisted;
        var newerProcessing = Video(owners[0], categories[1], now);
        newerProcessing.PublishedAt = now.AddMinutes(-4);
        newerProcessing.Status = VideoStatus.Processing;
        owners[0].Channel.BannerUrl = "/author-banner.webp";
        db.AddRange(snapshot, lowerCategoryRank, secondCategoryRank, hiddenTopRank, newest, newerPrivate, newerProcessing);
        db.AddRange(regular);
        db.AddRange(shorts);
        db.ChannelSubscriptions.Add(new() { ChannelId = owners[0].Channel.Id, UserId = owners[1].Id });
        db.TrendingEntries.AddRange(new[] { hiddenTopRank, regular[0], regular[1], secondCategoryRank, lowerCategoryRank }
            .Concat(regular.Skip(2)).Select((video, index) => Entry(snapshot, video, index + 1)));
        for (var index = 0; index < shorts.Length; index++)
        {
            var entry = Entry(snapshot, shorts[index], index + 1);
            entry.Type = TrendingType.Shorts;
            db.TrendingEntries.Add(entry);
        }
        for (var index = 0; index < owners.Length; index++)
        {
            db.TrendingEntries.AddRange(
                new TrendingEntry { SnapshotId = snapshot.Id, Position = index + 1, PeriodHours = 1,
                    Type = TrendingType.Authors, EntityId = owners[index].Channel.Id, Score = 1, NetSubscribers = 3 },
                new TrendingEntry { SnapshotId = snapshot.Id, Position = index + 1, PeriodHours = 1,
                    Type = TrendingType.Categories, EntityId = categories[index].Id, Score = 1 });
        }
        await db.SaveChangesAsync();

        await using var app = await StartApiAsync(test, settings);
        using var client = app.GetTestClient();
        var overview = (await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m"))!;
        Assert.Equal(4, overview.Videos.Items.Count);
        Assert.Equal(7, overview.Shorts.Items.Count);
        Assert.Equal(4, overview.Authors.Items.Count);
        Assert.Equal(4, overview.Categories.Items.Count);
        Assert.All(new[] { overview.Videos, overview.Shorts, overview.Authors, overview.Categories },
            lane => Assert.True(lane.HasMore));

        var authorEntry = overview.Authors.Items[0];
        Assert.Equal(3, authorEntry.NetSubscribers);
        var author = authorEntry.Channel!;
        Assert.Equal("/author-banner.webp", author.BannerUrl);
        Assert.Equal(1, author.SubscribersCount);
        Assert.Equal(newest.Id, author.LatestVideo!.VideoId);
        Assert.Equal(new[] { regular[0].Id, secondCategoryRank.Id },
            overview.Categories.Items[0].Category!.Videos.Select(video => video.VideoId));
        Assert.Single(overview.Categories.Items[1].Category!.Videos);

        var detail = (await client.GetFromJsonAsync<TrendingPageResponse>("/api/trending/shorts?period=60m"))!;
        Assert.Equal(8, detail.Items.Count);

        await using var update = test.Open();
        var moved = await update.Videos.SingleAsync(video => video.Id == secondCategoryRank.Id);
        moved.CategoryId = categories[1].Id;
        await update.SaveChangesAsync();
        var refreshed = (await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m"))!;
        Assert.Equal(new[] { regular[0].Id, lowerCategoryRank.Id },
            refreshed.Categories.Items[0].Category!.Videos.Select(video => video.VideoId));
    }

    [PostgresFact]
    public async Task PublisherSerializesCyclesAndRollsBackAnIncompleteSnapshot()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        var settings = CoveredSettings();
        await using var db = test.Open();
        var now = DateTime.UtcNow;
        var video = Video(User(), Category(), now);
        var previous = Snapshot(settings, now.AddMinutes(-10));
        var expired = Snapshot(settings, now.AddDays(-2));
        db.AddRange(video, previous, expired, Entry(previous, video, 1));
        db.AddRange(Enumerable.Range(0, 8).Select(_ => View(video.Id, now.AddMinutes(-5))));
        await db.SaveChangesAsync();

        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead))
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({TrendingPublisher.AdvisoryLockKey})");
            await using var concurrent = test.Open();
            Assert.False(await Publisher(concurrent, settings).PublishAsync(default));
            Assert.Equal(2, await concurrent.TrendingSnapshots.CountAsync());
        }

        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "TrendingEntries" ADD CONSTRAINT "test_snapshot_failure" CHECK ("Position" > 1) NOT VALID""");
        await using var publishing = test.Open();
        await Assert.ThrowsAsync<DbUpdateException>(() => Publisher(publishing, settings).PublishAsync(default));
        Assert.Equal(previous.Id, await db.TrendingSnapshots.OrderByDescending(row => row.AsOfUtc).Select(row => row.Id).FirstAsync());
        Assert.Equal(previous.Id, await db.TrendingEntries.Select(row => row.SnapshotId).SingleAsync());

        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "TrendingEntries" DROP CONSTRAINT "test_snapshot_failure" """);
        Assert.True(await Publisher(publishing, settings).PublishAsync(default));
        Assert.False(await Publisher(publishing, settings).PublishAsync(default));
        Assert.Equal(2, await db.TrendingSnapshots.CountAsync());
        Assert.False(await db.TrendingSnapshots.AnyAsync(row => row.Id == expired.Id));
    }

    [PostgresFact]
    public async Task ApiExposesSeparateCoverageAndRespectsChangesToConfirmedBoundaries()
    {
        await using var test = await TrendingDatabase.CreateAsync();
        var settings = new TrendingSettings { ViewsAvailableSinceUtc = DateTimeOffset.UtcNow.AddHours(-3) };
        await using var db = test.Open();
        Assert.True(await Publisher(db, settings).PublishAsync(default));
        await using var app = await StartApiAsync(test, settings);
        using var client = app.GetTestClient();
        var hour = await client.GetFromJsonAsync<TrendingOverviewResponse>("/api/trending?period=60m");
        Assert.Equal("ready", hour!.Videos.Status);
        Assert.Empty(hour.Videos.Items);
        Assert.Equal("warming_up", hour.Authors.Status);
        Assert.Null(hour.Authors.ReadyAtUtc);
        var weekly = await client.GetFromJsonAsync<TrendingPageResponse>("/api/trending/categories?period=7d");
        Assert.Equal("warming_up", weekly!.Status);
        Assert.NotNull(weekly.ReadyAtUtc);

        var laterCoverage = new TrendingSettings { ViewsAvailableSinceUtc = DateTimeOffset.UtcNow };
        await using var updatedApp = await StartApiAsync(test, laterCoverage);
        using var updatedClient = updatedApp.GetTestClient();
        var updated = await updatedClient.GetFromJsonAsync<TrendingPageResponse>("/api/trending/videos?period=60m");
        Assert.Equal("warming_up", updated!.Status);
        Assert.Null(updated.SnapshotId);
    }

    private static TrendingPublisher Publisher(ApplicationDbContext db, TrendingSettings settings) =>
        new(db, new TrendingMetrics(db), Options.Create(settings));

    private static TrendingSettings CoveredSettings() => new()
    {
        ViewsAvailableSinceUtc = DateTimeOffset.UtcNow.AddDays(-20),
        SubscriptionsAvailableSinceUtc = DateTimeOffset.UtcNow.AddDays(-10)
    };

    private static async Task<WebApplication> StartApiAsync(TrendingDatabase test, TrendingSettings settings)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(TrendingController).Assembly);
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(test.ConnectionString,
            npgsql => npgsql.EnableRetryOnFailure()));
        builder.Services.AddSingleton(Options.Create(settings));
        builder.Services.AddScoped<TrendingReadService>();
        var app = builder.Build();
        app.MapControllers();
        await app.StartAsync();
        return app;
    }

    private static TrendingSnapshot Snapshot(TrendingSettings settings, DateTime asOf) => new()
    {
        Id = Guid.NewGuid(), AsOfUtc = asOf,
        ViewsAvailableSinceUtc = settings.Coverage.ViewsSinceUtc,
        SubscriptionsAvailableSinceUtc = settings.Coverage.SubscriptionsSinceUtc
    };

    private static TrendingEntry Entry(TrendingSnapshot snapshot, Video video, int position) => new()
    {
        SnapshotId = snapshot.Id, Position = position, PeriodHours = 1, Type = TrendingType.Videos,
        EntityId = video.Id, Score = 1, CurrentViews = 15
    };

    private static User User()
    {
        var id = Guid.NewGuid();
        return new()
        {
            Id = id, Username = id.ToString("N"), DisplayName = "Viewer", CreatedAt = DateTime.UtcNow,
            Channel = new() { Id = Guid.NewGuid(), UserId = id, Name = "Channel", Slug = id.ToString("N") }
        };
    }

    private static Category Category() => new() { Id = Guid.NewGuid(), Name = Guid.NewGuid().ToString("N") };

    private static Video Video(User author, Category category, DateTime asOf) => new()
    {
        Id = Guid.NewGuid(), Author = author, Channel = author.Channel, Category = category,
        Status = VideoStatus.Ready, Visibility = VideoVisibility.Public, Title = "Public video",
        CreatedAt = asOf.AddYears(-1), PublishedAt = asOf.AddYears(-1)
    };

    private static VideoView View(Guid videoId, DateTime qualifiedAt, Guid? user = null, Guid? anonymous = null,
        bool qualified = true) => new()
    {
        VideoId = videoId, UserId = user, AnonymousViewerId = anonymous, SessionId = Guid.NewGuid(),
        ViewedAt = qualifiedAt.AddDays(-15), QualifiedAt = qualifiedAt, IsQualified = qualified
    };

    private static Comment Comment(Guid videoId, Guid authorId, DateTime createdAt, bool deleted = false) => new()
    {
        VideoId = videoId, AuthorId = authorId, CreatedAt = createdAt, Text = "Comment", IsDeleted = deleted
    };

    private static ChannelSubscriptionEvent Subscription(Guid channelId, DateTime createdAt,
        ChannelSubscriptionEventType type, Guid? userId = null) => new()
    {
        Id = Guid.NewGuid(), ChannelId = channelId, UserId = userId, EventType = type, CreatedAt = createdAt
    };

    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(TrendingDatabase.EnvironmentVariable)))
            {
                Skip = $"Set {TrendingDatabase.EnvironmentVariable} to run against isolated PostgreSQL.";
            }
        }
    }

    private sealed class TrendingDatabase(string adminConnection, string schema) : IAsyncDisposable
    {
        internal const string EnvironmentVariable = "VEYRA_TRENDING_TEST_POSTGRES";

        internal string ConnectionString => new NpgsqlConnectionStringBuilder(adminConnection) { SearchPath = schema }.ConnectionString;

        internal static async Task<TrendingDatabase> CreateAsync()
        {
            var builder = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(EnvironmentVariable));
            if (builder.Database != "veyra_trending_test" || builder.Username != "trending_test")
            {
                throw new InvalidOperationException("Use a disposable veyra_trending_test database with user trending_test.");
            }

            var schemaName = $"trending_{Guid.NewGuid():N}";
            var database = new TrendingDatabase(builder.ConnectionString, schemaName);
            await database.ExecuteDdlAsync($"CREATE SCHEMA {schemaName}");
            try
            {
                await using var context = database.Open();
                await context.Database.MigrateAsync();
                return database;
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }
        }

        internal ApplicationDbContext Open() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.EnableRetryOnFailure()).Options);

        public async ValueTask DisposeAsync() => await ExecuteDdlAsync($"DROP SCHEMA {schema} CASCADE");

        private async Task ExecuteDdlAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(adminConnection);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
