export type VideoVisibility = "Public" | "Unlisted" | "Private";

export interface VideoResponse {
  id: string;
  title: string;
  description: string;
  videoUrl: string;
  thumbnailUrl: string | null;
  hasCustomThumbnail: boolean;
  visibility: VideoVisibility;
  isReadyForPlayback: boolean;
  authorId: string;
  categoryId: string;
  viewsCount: number;
  createdAt: string;
}
