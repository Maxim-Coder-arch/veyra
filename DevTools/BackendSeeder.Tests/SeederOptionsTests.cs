using BackendSeeder;
using Xunit;

namespace BackendSeeder.Tests;

public class SeederOptionsTests
{
    [Fact]
    public void Parses_command_and_flags()
    {
        var options = SeederOptions.Parse(new[]
        {
            "import",
            "--media-seeder", @"C:\temp\MediaSeeder",
            "--state", @"C:\temp\state.json",
            "--batch", "veyra-dev-2026-12",
            "--allow-remote-write",
            "--limit", "5",
            "--wait-seconds", "120",
            "--poll-seconds", "3",
            "--process-local",
            "--views", "7"
        });

        Assert.Equal("import", options.Command);
        Assert.Equal(@"C:\temp\MediaSeeder", options.MediaSeederRoot);
        Assert.Equal("veyra-dev-2026-12", options.BatchId);
        Assert.True(options.AllowRemoteWrite);
        Assert.True(options.ProcessLocal);
        Assert.Equal(5, options.Limit);
        Assert.Equal(120, options.WaitSeconds);
        Assert.Equal(3, options.PollSeconds);
        Assert.Equal(7, options.Views);
    }

    [Fact]
    public void Default_command_is_run()
    {
        var options = SeederOptions.Parse(new[] { "--allow-remote-write" });

        Assert.Equal("run", options.Command);
        Assert.True(options.AllowRemoteWrite);
    }

    [Fact]
    public void Unknown_parameter_throws()
    {
        Assert.Throws<ArgumentException>(() => SeederOptions.Parse(new[] { "validate", "--unknown" }));
    }

    [Fact]
    public void Missing_value_throws()
    {
        Assert.Throws<ArgumentException>(() => SeederOptions.Parse(new[] { "validate", "--limit" }));
    }
}
