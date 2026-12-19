using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BackendSeeder.Tests;

public class ImportFlowTests
{
    private static string StatePath(TempMediaSeeder seeder) =>
        Path.Combine(seeder.Root, "state", "seeder-state.json");

    private static async Task MarkVideosReadyAndPublicAsync(TestHost host)
    {
        using var scope = host.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        foreach (var video in await db.Videos.ToListAsync())
        {
            video.Status = VideoStatus.Ready;
            video.Visibility = VideoVisibility.Public;
            video.DurationSeconds = video.ContentType == VideoContentType.Short ? 45 : 120;
            video.PublishedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Import_creates_creators_and_uploads_videos()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 2, regular: 1, shorts: 1);
        using var host = new TestHost();
        await host.SeedCategoriesAsync("Путешествия", "Животные");
        var runner = host.CreateRunner(seeder);

        var code = await runner.ImportAsync(CancellationToken.None);

        Assert.Equal(0, code);
        var state = new StateStore(StatePath(seeder)).Load();
        Assert.Equal(2, state.Creators.Count);
        Assert.All(state.Creators.Values, creator => Assert.NotEqual(Guid.Empty, creator.UserId));
        Assert.Equal(2, state.Videos.Count);
        Assert.All(state.Videos.Values, video => Assert.NotEqual(Guid.Empty, video.VideoId));
        Assert.All(state.Videos.Values, video => Assert.Contains(video.Status, new[] { "uploaded", "processing" }));
        Assert.Equal(2, host.Uploader.Uploads.Count);

        using var scope = host.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.User.CountAsync());
        Assert.Equal(2, await db.Channels.CountAsync());
        Assert.Equal(2, await db.Videos.CountAsync());
        Assert.Equal(2, await db.VideoUploadSessions.CountAsync(s => s.Status == VideoUploadStatus.Completed));
        Assert.Equal(2, await db.VideoProcessingJobs.CountAsync());
    }

    [Fact]
    public async Task Repeated_import_does_not_create_duplicates()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 2, regular: 1, shorts: 1);
        using var host = new TestHost();
        await host.SeedCategoriesAsync("Путешествия", "Животные");
        var runner = host.CreateRunner(seeder);

        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));
        var uploadsAfterFirst = host.Uploader.Uploads.Count;

        var secondCode = await runner.ImportAsync(CancellationToken.None);

        Assert.Equal(0, secondCode);
        Assert.Equal(uploadsAfterFirst, host.Uploader.Uploads.Count);
        using var scope = host.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.User.CountAsync());
        Assert.Equal(2, await db.Videos.CountAsync());
    }

    [Fact]
    public async Task Import_with_lost_state_recovers_existing_creators_and_videos()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 2, regular: 1, shorts: 1);
        using var host = new TestHost();
        await host.SeedCategoriesAsync("Путешествия", "Животные");
        var runner = host.CreateRunner(seeder);
        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));
        var uploadsAfterFirst = host.Uploader.Uploads.Count;

        File.Delete(StatePath(seeder));
        var recoveredRunner = host.CreateRunner(seeder);
        var code = await recoveredRunner.ImportAsync(CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Equal(uploadsAfterFirst, host.Uploader.Uploads.Count);
        var state = new StateStore(StatePath(seeder)).Load();
        Assert.Equal(2, state.Creators.Count);
        Assert.Equal(2, state.Videos.Count);
        Assert.All(state.Creators.Values, creator => Assert.Equal("existing", creator.Status));
        using var scope = host.Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.User.CountAsync());
        Assert.Equal(2, await db.Videos.CountAsync());
    }

    [Fact]
    public async Task Import_publishes_ready_videos()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 2, regular: 1, shorts: 1);
        using var host = new TestHost();
        await host.SeedCategoriesAsync("Путешествия", "Животные");
        var runner = host.CreateRunner(seeder);
        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));

        await MarkVideosReadyAndPublicAsync(host);
        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));

        var state = new StateStore(StatePath(seeder)).Load();
        Assert.All(state.Videos.Values, video => Assert.Equal("published", video.Status));
    }

    [Fact]
    public async Task Activity_creates_views_reactions_comments_and_is_idempotent()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 2, regular: 1, shorts: 1);
        using var host = new TestHost();
        await host.SeedCategoriesAsync("Путешествия", "Животные");
        var runner = host.CreateRunner(seeder);
        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));
        await MarkVideosReadyAndPublicAsync(host);
        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));

        var activityCode = await runner.ActivityAsync(CancellationToken.None);

        Assert.Equal(0, activityCode);
        int views, reactions, comments;
        using (var scope = host.Provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            views = await db.VideoViews.CountAsync();
            reactions = await db.VideoReactions.CountAsync();
            comments = await db.Comments.CountAsync();
            Assert.True(views > 0);
            Assert.True(reactions > 0);
            Assert.True(comments > 0);
            Assert.All(await db.VideoViews.ToListAsync(), view =>
            {
                Assert.True(view.IsQualified);
                Assert.True(view.WatchedSeconds > 0);
                Assert.NotNull(view.SessionId);
                Assert.NotEqual(Guid.Empty, view.SessionId!.Value);
            });
            Assert.All(await db.Videos.ToListAsync(), video => Assert.True(video.ViewsCount > 0));
        }

        var state = new StateStore(StatePath(seeder)).Load();
        Assert.Equal(2, state.Activity.Count);
        Assert.All(state.Activity.Values, activity => Assert.True(activity.Done));

        Assert.Equal(0, await runner.ActivityAsync(CancellationToken.None));
        using (var scope = host.Provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(views, await db.VideoViews.CountAsync());
            Assert.Equal(reactions, await db.VideoReactions.CountAsync());
            Assert.Equal(comments, await db.Comments.CountAsync());
        }
    }

    [Fact]
    public async Task Report_writes_json_summary()
    {
        using var seeder = TempMediaSeeder.WithDefaultContent(creators: 2, regular: 1, shorts: 1);
        using var host = new TestHost();
        await host.SeedCategoriesAsync("Путешествия", "Животные");
        var runner = host.CreateRunner(seeder);
        Assert.Equal(0, await runner.ImportAsync(CancellationToken.None));

        var code = await runner.ReportAsync(CancellationToken.None);

        Assert.Equal(0, code);
        var reportPath = Path.Combine(seeder.Root, "state", "report.json");
        Assert.True(File.Exists(reportPath));
        var json = await File.ReadAllTextAsync(reportPath);
        Assert.Contains("\"inState\": 2", json);
        Assert.Contains("\"usersInDatabase\": 2", json);
        Assert.Contains("\"inDatabase\": 2", json);
    }
}
