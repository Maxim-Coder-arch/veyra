import type { VideoContentType } from "./video-card";

export type VideoVisibility = "Public" | "Unlisted" | "Private";

export interface VideoResponse {
  id: string;
  title: string;
  description: string;
  videoUrl: string;
  thumbnailUrl: string | null;
  hasCustomThumbnail: boolean;
  visibility: VideoVisibility;
  contentType: VideoContentType;
  isReadyForPlayback: boolean;
  authorId: string;
  categoryId: string;
  viewsCount: number;
  createdAt: string;
}
