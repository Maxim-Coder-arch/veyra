import type { FeaturedVideoData } from "@/entities/video";

export interface FeaturedVideoProps {
  videos: readonly FeaturedVideoData[];
}

export interface FeaturedSlideProps {
  video: FeaturedVideoData;
  width: number;
}

export interface FeaturedVideoControlsProps {
  videos: readonly FeaturedVideoData[];
  selectedIndex: number;
  onMove: (direction: -1 | 1) => void;
  onSelect: (index: number) => void;
}
