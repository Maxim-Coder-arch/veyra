import type { VideoCardDto } from "./public-video";

interface CursorPage {
  hasMore: boolean;
  nextCursor: string | null;
}

export interface FeedItem {
  position: number;
  video: VideoCardDto;
}

export interface FeedPage extends CursorPage {
  feedSessionId: string;
  items: FeedItem[];
}

export interface HomeFeedPage extends FeedPage {
  mode: "Popular" | "Personalized";
  algorithmVersion: string;
  shorts: FeedItem[];
}

export function nextFeedCursor(page: FeedPage) {
  return page.hasMore && page.nextCursor
    ? { cursor: page.nextCursor, feedSessionId: page.feedSessionId }
    : undefined;
}

export function uniqueVideos<T extends { videoId: string }>(items: readonly T[], excluded: readonly string[] = []) {
  const seen = new Set(excluded);
  return items.filter((video) => {
    if (seen.has(video.videoId)) return false;
    seen.add(video.videoId);
    return true;
  });
}
