using BackendSeeder;
using Xunit;

namespace BackendSeeder.Tests;

public class StateStoreTests
{
    [Fact]
    public void Missing_state_file_returns_empty_state()
    {
        var path = Path.Combine(Path.GetTempPath(), "veyra-state-" + Guid.NewGuid().ToString("N"), "state.json");
        var store = new StateStore(path);

        var state = store.Load();

        Assert.Empty(state.Creators);
        Assert.Empty(state.Videos);
        Assert.Empty(state.Activity);
    }

    [Fact]
    public void State_roundtrips_mapping_and_activity()
    {
        var directory = Path.Combine(Path.GetTempPath(), "veyra-state-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "state.json");
        var store = new StateStore(path);

        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var state = new SeederState
        {
            BatchId = "test-batch",
            Creators =
            {
                ["creator-01"] = new CreatorState
                {
                    Id = "creator-01",
                    UserId = userId,
                    ChannelId = Guid.NewGuid(),
                    Username = "seed_creator_01",
                    Status = "created"
                }
            },
            Videos =
            {
                ["wm-test0001"] = new VideoState
                {
                    Id = "wm-test0001",
                    VideoId = videoId,
                    AuthorUserId = userId,
                    UploadSessionId = Guid.NewGuid(),
                    Status = "published"
                }
            },
            Activity =
            {
                ["wm-test0001"] = new ActivityState { VideoId = "wm-test0001", Done = true, Views = 5, Likes = 2, Comments = 1 }
            }
        };

        store.Save(state);
        var loaded = store.Load();

        Assert.Equal("test-batch", loaded.BatchId);
        Assert.Equal(userId, loaded.Creators["creator-01"].UserId);
        Assert.Equal(videoId, loaded.Videos["wm-test0001"].VideoId);
        Assert.True(loaded.Activity["wm-test0001"].Done);
        Assert.Equal(5, loaded.Activity["wm-test0001"].Views);
        Assert.False(File.Exists(path + ".tmp"));
        File.Delete(path);
    }

    [Fact]
    public void State_file_does_not_contain_passwords()
    {
        var directory = Path.Combine(Path.GetTempPath(), "veyra-state-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "state.json");
        var store = new StateStore(path);
        store.Save(new SeederState
        {
            Creators = { ["creator-01"] = new CreatorState { Id = "creator-01", UserId = Guid.NewGuid(), Username = "seed_creator_01" } }
        });

        var json = File.ReadAllText(path);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
        File.Delete(path);
    }
}
