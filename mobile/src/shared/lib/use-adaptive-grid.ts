import { useState } from "react";
import type { LayoutChangeEvent } from "react-native";

interface AdaptiveGridOptions {
  minItemWidth: number;
  gap: number;
}

export function useAdaptiveGrid({ minItemWidth, gap }: AdaptiveGridOptions) {
  const [width, setWidth] = useState(0);

  const columns = width
    ? Math.max(1, Math.floor((width + gap) / (minItemWidth + gap)))
    : 1;

  const itemWidth =
    width > 0 ? (width - gap * (columns - 1)) / columns : undefined;

  const handleLayout = (event: LayoutChangeEvent) => {
    setWidth(event.nativeEvent.layout.width);
  };

  return { handleLayout, itemWidth };
}
