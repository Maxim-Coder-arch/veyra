using Backend.Application.Common;
using Xunit;

namespace Backend.Tests;

public class VideoTranscodingPlanTests
{
    [Theory]
    [InlineData(1920, 1080, "720p:1280x720:2800,480p:854x480:1200")]
    [InlineData(1280, 720, "720p:1280x720:2800,480p:854x480:1200")]
    [InlineData(854, 480, "480p:854x480:1200")]
    [InlineData(960, 540, "480p:854x480:1200")]
    [InlineData(640, 360, "360p:640x360:800")]
    [InlineData(641, 361, "360p:640x360:800")]
    [InlineData(1080, 1920, "720p:406x720:2800,480p:270x480:1200")]
    public void Create_Builds_Expected_Variants_Without_Upscaling(
        int width,
        int height,
        string expected)
    {
        var plans = VideoTranscodingPlan.Create(width, height);

        Assert.Equal(
            expected,
            string.Join(',', plans.Select(plan => $"{plan.Name}:{plan.Width}x{plan.Height}:{plan.BitrateKbps}")));

        Assert.All(plans, plan =>
        {
            Assert.True(plan.Width > 0 && plan.Width % 2 == 0);
            Assert.True(plan.Height > 0 && plan.Height % 2 == 0);
            Assert.True(plan.Width <= width || height >= 480);
            Assert.True(plan.Height <= height || height >= 480);
        });
    }

    [Fact]
    public void Create_Rejects_Invalid_Dimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VideoTranscodingPlan.Create(0, 720));
        Assert.Throws<ArgumentOutOfRangeException>(() => VideoTranscodingPlan.Create(1280, 0));
    }
}
