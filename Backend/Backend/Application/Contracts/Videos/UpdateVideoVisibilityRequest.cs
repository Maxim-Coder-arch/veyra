using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Videos;

public sealed record UpdateVideoVisibilityRequest(VideoVisibility? Visibility, VideoVisibility? ExpectedVisibility);
