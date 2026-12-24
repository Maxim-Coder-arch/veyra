import type { VideoCardDto } from "./public-video";
import type { FeedVideo } from "./types";

export function formatDuration(seconds: number) {
  const total = Math.floor(Math.max(0, seconds));
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor(total / 60) % 60;
  const rest = String(total % 60).padStart(2, "0");
  return hours ? `${hours}:${String(minutes).padStart(2, "0")}:${rest}` : `${minutes}:${rest}`;
}

export const formatCount = new Intl.NumberFormat("ru", { notation: "compact", maximumFractionDigits: 1 });
export const formatDate = new Intl.DateTimeFormat("ru", { dateStyle: "medium" });

export function presentVideo(video: VideoCardDto): FeedVideo {
  return {
    id: video.videoId,
    title: video.title,
    image: video.thumbnailUrl ?? "",
    remote: true,
    author: {
      id: video.channelId,
      name: video.channelName || video.authorName,
      avatarUrl: video.channelAvatarUrl || video.authorAvatarUrl,
    },
    duration: video.durationSeconds == null ? "" : formatDuration(video.durationSeconds),
    views: `${formatCount.format(video.viewsCount)} просм.`,
    vertical: video.contentType === "Short",
  };
}
