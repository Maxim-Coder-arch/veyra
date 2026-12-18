namespace Backend.Application.Common;

public sealed record VideoVariantPlan(string Name, int Width, int Height, int BitrateKbps);

public static class VideoTranscodingPlan
{
    public const int AudioBitrateKbps = 128;

    private const int MaxHeight = 720;
    private const int MiddleHeight = 480;

    public static IReadOnlyList<VideoVariantPlan> Create(int sourceWidth, int sourceHeight)
    {
        if (sourceWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceWidth));
        }

        if (sourceHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceHeight));
        }

        var plans = new List<VideoVariantPlan>();

        if (sourceHeight >= MaxHeight)
        {
            plans.Add(CreatePlan("720p", sourceWidth, sourceHeight, MaxHeight, 2800));
            plans.Add(CreatePlan("480p", sourceWidth, sourceHeight, MiddleHeight, 1200));
        }
        else if (sourceHeight >= MiddleHeight)
        {
            plans.Add(CreatePlan("480p", sourceWidth, sourceHeight, MiddleHeight, 1200));
        }
        else
        {
            var height = MakeEvenFloor(sourceHeight);
            plans.Add(CreatePlan($"{height}p", sourceWidth, sourceHeight, height, 800));
        }

        return plans;
    }

    private static VideoVariantPlan CreatePlan(
        string name,
        int sourceWidth,
        int sourceHeight,
        int targetHeight,
        int bitrateKbps)
    {
        var height = MakeEvenFloor(targetHeight);
        var scaledWidth = sourceWidth * (double)height / sourceHeight;
        var width = Math.Max(2, (int)Math.Round(scaledWidth / 2.0, MidpointRounding.AwayFromZero) * 2);

        return new VideoVariantPlan(name, width, height, bitrateKbps);
    }

    private static int MakeEvenFloor(int value)
    {
        var even = value - value % 2;
        return Math.Max(2, even);
    }
}
