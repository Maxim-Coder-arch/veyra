import type { VideoCardDto } from "@/entities/video";

interface HistoryItem {
  video: VideoCardDto;
  lastViewedAt: string;
  watchedSeconds: number;
  progressPercent: number | null;
  isCompleted: boolean;
}

interface LikedItem {
  video: VideoCardDto;
  likedAt: string;
}

interface CommentedItem {
  video: VideoCardDto;
  lastCommentedAt: string;
  userCommentsCount: number;
}

export interface LibraryChannel {
  channelId: string;
  channelName: string;
  channelSlug: string;
  channelDescription: string | null;
  channelAvatarUrl: string | null;
  channelBannerUrl: string | null;
  subscribersCount: number;
  videosCount: number;
  subscribedAt: string;
}

export interface LibraryItems {
  history: HistoryItem;
  liked: LikedItem;
  subscriptions: LibraryChannel;
  commented: CommentedItem;
}

export interface LibraryPage<T> {
  items: T[];
  nextCursor: string | null;
  hasMore: boolean;
}
