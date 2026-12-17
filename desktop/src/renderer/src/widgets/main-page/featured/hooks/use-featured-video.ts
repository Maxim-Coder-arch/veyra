import { useState } from "react";

import type { FeaturedVideoData } from "@/entities/video";

export const useFeaturedVideo = (videos: readonly FeaturedVideoData[]) => {
  const [selected, setSelected] = useState(0);

  const selectedIndex = videos.length ? selected % videos.length : 0;
  const video = videos[selectedIndex];

  const move = (direction: -1 | 1) => {
    setSelected((current) => {
      if (!videos.length) return 0;

      return (current + direction + videos.length) % videos.length;
    });
  };

  const select = (index: number) => {
    setSelected(index);
  };

  return {
    video,
    selectedIndex,
    move,
    select,
  };
};