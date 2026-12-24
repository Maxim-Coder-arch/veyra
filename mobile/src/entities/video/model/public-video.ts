export type VideoContentType = "Video" | "Short";
export type PlaybackSource = "Feed" | "Direct" | "Channel" | "Recommendations";

export interface WatchVideo {
  videoId: string;
  title: string;
  description: string;
  thumbnailUrl: string | null;
  durationSeconds: number | null;
  contentType: VideoContentType;
  publishedAt: string;
  viewsCount: number;
  categoryId: string;
  categoryName: string;
}

export interface VideoCardDto extends WatchVideo {
  likesCount: number;
  dislikesCount: number;
  channelId: string;
  channelName: string;
  channelSlug: string;
  channelAvatarUrl: string | null;
  authorId: string;
  authorName: string;
  authorAvatarUrl: string | null;
}

export interface WatchChannel {
  channelId: string;
  channelName: string;
  channelSlug: string;
  channelAvatarUrl: string | null;
  channelDescription: string | null;
  subscribersCount: number;
  isSubscribedByCurrentUser: boolean;
}

export interface WatchPage {
  video: WatchVideo;
  channel: WatchChannel;
  likesCount: number;
  dislikesCount: number;
  currentUserReaction: boolean | null;
  commentsCount: number;
}
