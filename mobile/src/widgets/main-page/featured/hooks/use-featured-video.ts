import { useCallback, useRef, useState } from "react";
import type { FlatList } from "react-native";

import type { FeaturedVideoData } from "@/entities/video";

export function useFeaturedVideo(
  videos: readonly FeaturedVideoData[],
  width: number,
) {
  const listRef = useRef<FlatList<FeaturedVideoData>>(null);
  const [selected, setSelected] = useState(0);

  const selectedIndex = videos.length ? selected % videos.length : 0;
  const video = videos[selectedIndex];

  const select = useCallback(
    (index: number) => {
      if (!videos.length) return;

      const next = (index + videos.length) % videos.length;
      setSelected(next);
      listRef.current?.scrollToIndex({ animated: true, index: next });
    },
    [videos.length],
  );

  const move = useCallback(
    (direction: -1 | 1) => {
      select(selectedIndex + direction);
    },
    [select, selectedIndex],
  );

  const handleScrollEnd = useCallback(
    (offsetX: number) => {
      if (!width) return;

      setSelected(Math.round(offsetX / width));
    },
    [width],
  );

  return {
    listRef,
    video,
    selectedIndex,
    move,
    select,
    handleScrollEnd,
  };
}
