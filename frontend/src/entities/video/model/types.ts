export type VideoAuthor = {
  id: string;
  name: string;
  avatarUrl?: string;
};

export type Video = {
  id: string;
  title: string;
  description?: string;
  thumbnailUrl?: string;
  duration: number;
  views: number;
  likes?: number;
  publishedAt: string;
  category: string;
  author: VideoAuthor;
};
