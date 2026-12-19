import type { VideoCardDto } from "./video-card";

export type WatchVideoData = Pick<VideoCardDto,
  "videoId" | "title" | "description" | "thumbnailUrl" | "durationSeconds" | "publishedAt" |
  "viewsCount" | "contentType" | "categoryId" | "categoryName"
>;

export interface WatchChannel {
  channelId: string;
  channelName: string;
  channelSlug: string;
  channelAvatarUrl: string | null;
  channelDescription: string | null;
  subscribersCount: number;
  isSubscribedByCurrentUser: boolean;
}

export interface WatchPageResponse {
  video: WatchVideoData;
  channel: WatchChannel;
  likesCount: number;
  dislikesCount: number;
  currentUserReaction: boolean | null;
  commentsCount: number;
}
