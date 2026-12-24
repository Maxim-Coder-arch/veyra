using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Studio;

internal static class StudioContentFilter
{
    internal static readonly string[] Buckets = ["processing", "failed", "unpublished"];

    internal static bool IsValid(string? filter) => filter is null or "published" or "uploading" or "transcoding" || Buckets.Contains(filter);

    internal static IQueryable<Video> Apply(IQueryable<Video> videos, string? filter) => filter switch
    {
        "processing" => videos.Where(video => video.Status == VideoStatus.Uploading || video.Status == VideoStatus.Processing),
        "uploading" => videos.Where(video => video.Status == VideoStatus.Uploading),
        "transcoding" => videos.Where(video => video.Status == VideoStatus.Processing),
        "failed" => videos.Where(video => video.Status == VideoStatus.Failed),
        "unpublished" => videos.Where(video => video.Status == VideoStatus.Ready && video.PublishedAt == null),
        _ => videos
    };

    internal static IQueryable<Video> Published(IQueryable<Video> videos, DateTime now) =>
        videos.Where(video => video.Status == VideoStatus.Ready && video.PublishedAt != null && video.PublishedAt <= now);
}
