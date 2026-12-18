import type { TrendingVideo } from "@/entities/video";

export interface EditorialFeatureProps {
  id: string;
  eyebrow: string;
  title: string;
  description: string;
  image: string;
  videos: readonly TrendingVideo[];
  reverse?: boolean;
}
