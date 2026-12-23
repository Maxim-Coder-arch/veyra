using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Studio;

internal static class StudioVideoListQuery
{
    internal const int MaxSearchLength = 200;

    internal static IQueryable<Video> Filter(IQueryable<Video> videos, string search, Guid? categoryId,
        VideoContentType? contentType, VideoVisibility? visibility, string? status, DateTime now)
    {
        if (search.Length > 0) videos = videos.Where(video => video.Title.ToLower().Contains(search));
        if (categoryId is { } category) videos = videos.Where(video => video.CategoryId == category);
        if (contentType is { } type) videos = videos.Where(video => video.ContentType == type);
        if (visibility is { } access) videos = videos.Where(video => video.Visibility == access);

        return status == "published" ? StudioContentFilter.Published(videos, now) : StudioContentFilter.Apply(videos, status);
    }

    internal static bool IsSort(string sort) =>
        sort is "date_desc" or "desc" or "date_asc" or "asc" or "published_desc" or "published_asc" or "views_desc";

    internal static IOrderedQueryable<Video> Sort(IQueryable<Video> videos, string sort) => sort switch
    {
        "date_asc" or "asc" => videos.OrderBy(video => video.CreatedAt).ThenBy(video => video.Id),
        "published_desc" => videos.OrderByDescending(video => video.PublishedAt.HasValue)
            .ThenByDescending(video => video.PublishedAt).ThenByDescending(video => video.Id),
        "published_asc" => videos.OrderByDescending(video => video.PublishedAt.HasValue)
            .ThenBy(video => video.PublishedAt).ThenBy(video => video.Id),
        "views_desc" => videos.OrderByDescending(video => video.ViewsCount)
            .ThenByDescending(video => video.CreatedAt).ThenByDescending(video => video.Id),
        _ => videos.OrderByDescending(video => video.CreatedAt).ThenByDescending(video => video.Id)
    };
}
