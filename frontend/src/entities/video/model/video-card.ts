export type VideoContentType = "Video" | "Short";

export type VideoFeedSource = "Feed" | "Search" | "Channel" | "Direct" | "Recommendations";

export interface VideoCardDto {
  videoId: string;
  title: string;
  description: string;
  thumbnailUrl: string | null;
  durationSeconds: number | null;
  contentType: VideoContentType;
  publishedAt: string;
  viewsCount: number;
  likesCount: number;
  dislikesCount: number;
  categoryId: string;
  categoryName: string;
  channelId: string;
  channelName: string;
  channelSlug: string;
  channelAvatarUrl: string | null;
  authorId: string;
  authorName: string;
  authorAvatarUrl: string | null;
}

export interface VideoFeedItem {
  position: number;
  video: VideoCardDto;
}

export interface VideoFeedPage {
  items: VideoFeedItem[];
  nextCursor: string | null;
  hasMore: boolean;
  feedSessionId: string;
}

export interface VideoFeedParams {
  limit?: number;
  cursor?: string | null;
  feedSessionId?: string | null;
  source?: VideoFeedSource;
  contentType?: VideoContentType;
  channelId?: string;
  categoryId?: string;
}

export interface HomeFeedPage extends VideoFeedPage {
  mode: "Popular" | "Personalized";
  shorts: VideoFeedItem[];
  algorithmVersion: string;
}

export interface FeedCursor {
  cursor: string;
  feedSessionId: string;
}
