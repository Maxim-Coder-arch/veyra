import { useState } from "react";
import { Text, View, type LayoutChangeEvent } from "react-native";

import { sizes, spacing } from "@/shared/config/theme";

import type { TrendingVideoGridProps } from "../../model/types";

import { TrendingVideoCard } from "./components/trending-video-card";

import { styles } from "../styles/trending-video-grid.styles";

export function TrendingVideoGrid({
  id,
  title,
  description,
  videos,
}: TrendingVideoGridProps) {
  const [width, setWidth] = useState(0);
  const columns = width >= 900 ? 4 : width >= 600 ? 3 : 2;
  const gap = spacing[4];
  const cardWidth =
    width > 0 ? (width - gap * (columns - 1)) / columns : undefined;

  const handleLayout = (event: LayoutChangeEvent) => {
    setWidth(event.nativeEvent.layout.width);
  };

  return (
    <View style={styles.section}>
      <View style={styles.heading}>
        <Text style={styles.title}>{title}</Text>

        {description && <Text style={styles.description}>{description}</Text>}
      </View>

      <View
        accessibilityLabel={title}
        onLayout={handleLayout}
        style={[styles.grid, { columnGap: gap, rowGap: spacing[5] }]}
      >
        {videos.map((video) => (
          <View
            key={video.id}
            style={cardWidth ? { width: cardWidth } : { width: "100%" }}
          >
            <TrendingVideoCard video={video} />
          </View>
        ))}
      </View>
    </View>
  );
}
