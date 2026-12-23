using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Studio;

public sealed record StudioComment(
    Guid Id, string Text, DateTime CreatedAt, Guid AuthorId, string AuthorName, string? AuthorAvatarUrl,
    Guid VideoId, string VideoTitle, VideoContentType ContentType);

public sealed record StudioCommentsResponse(
    IReadOnlyList<StudioComment> Items, StudioComment? Focus, int Page, bool HasMore);
