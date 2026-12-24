using Backend.Application.Contracts.Videos;

namespace Backend.Application.Contracts.Library;

/// <summary>Запись истории просмотров: карточка видео и последний прогресс просмотра.</summary>
public class LibraryHistoryItemResponse
{
    public VideoCardResponse Video { get; set; } = new();

    // Время последнего посещения страницы просмотра (учитывает обновления прогресса).
    public DateTime LastViewedAt { get; set; }

    public int WatchedSeconds { get; set; }

    // Доля просмотренного от длительности в процентах; null, если длительность видео неизвестна.
    public double? ProgressPercent { get; set; }
    public bool IsCompleted { get; set; }
}

/// <summary>Понравившееся видео: карточка и дата реакции.</summary>
public class LibraryLikedItemResponse
{
    public VideoCardResponse Video { get; set; } = new();
    public DateTime LikedAt { get; set; }
}

/// <summary>Видео, под которым текущий пользователь оставлял комментарии.</summary>
public class LibraryCommentedItemResponse
{
    public VideoCardResponse Video { get; set; } = new();
    public DateTime LastCommentedAt { get; set; }

    // Сколько комментариев (включая ответы) пользователь оставил под этим видео.
    public int UserCommentsCount { get; set; }
}

/// <summary>Карточка канала из списка подписок пользователя.</summary>
public class LibraryChannelItemResponse
{
    public Guid ChannelId { get; set; }
    public string ChannelName { get; set; } = string.Empty;
    public string ChannelSlug { get; set; } = string.Empty;
    public string? ChannelDescription { get; set; }
    public string? ChannelAvatarUrl { get; set; }
    public string? ChannelBannerUrl { get; set; }
    public int SubscribersCount { get; set; }

    // Количество опубликованных видео канала (Ready + Public).
    public int VideosCount { get; set; }
    public DateTime SubscribedAt { get; set; }
}
