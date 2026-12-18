export type VideoVisibility = "Public" | "Unlisted" | "Private";

export interface VideoResponse {
  id: string;
  title: string;
  description: string;
  videoUrl: string;
  thumbnailUrl: string | null;
  hasCustomThumbnail: boolean;
  visibility: VideoVisibility;
  authorId: string;
  categoryId: string;
  viewsCount: number;
  createdAt: string;
}
