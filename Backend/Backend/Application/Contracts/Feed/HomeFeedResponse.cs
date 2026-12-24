using Backend.Application.Contracts.Videos;
using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Feed;

public class HomeFeedResponse : VideoFeedResponse
{
    public HomeFeedMode Mode { get; set; }
    public string AlgorithmVersion { get; set; } = string.Empty;
    public List<VideoFeedItemResponse> Shorts { get; set; } = new();
}
