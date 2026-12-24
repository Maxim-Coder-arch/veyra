import type { StudioVideo } from ".";

export function studioPublicationState(video: Pick<StudioVideo, "status" | "isReadyForPlayback" | "publishedAt">) {
  switch (video.status) {
    case "Uploading": return { label: "Загружается", tone: "working" } as const;
    case "Processing": return { label: "Обрабатывается", tone: "working" } as const;
    case "Failed": return { label: "Загрузка или обработка завершилась ошибкой", tone: "error" } as const;
    case "Ready":
      return video.publishedAt
        ? { label: "Опубликовано", tone: "published" } as const
        : { label: "Готово к публикации", tone: "ready" } as const;
    default:
      return video.isReadyForPlayback
        ? { label: "Доступно для просмотра", tone: "ready" } as const
        : { label: "Состояние недоступно", tone: "unknown" } as const;
  }
}

export const visibilityLabel = {
  Public: "Публичное",
  Unlisted: "По ссылке",
  Private: "Приватное",
} as const;

export function studioWatchHref(video: Pick<StudioVideo, "id" | "contentType" | "isReadyForPlayback">) {
  if (!video.isReadyForPlayback) return null;
  return `${video.contentType === "Short" ? "/shorts" : "/video"}/${encodeURIComponent(video.id)}`;
}

export function canShareStudioVideo(video: Pick<StudioVideo, "visibility" | "publishedAt" | "isReadyForPlayback">) {
  return video.isReadyForPlayback && Boolean(video.publishedAt) && video.visibility !== "Private";
}
