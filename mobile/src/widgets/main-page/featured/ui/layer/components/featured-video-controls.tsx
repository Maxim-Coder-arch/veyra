import { ArrowLeft, ArrowRight } from "lucide-react-native";
import { Pressable, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";

import type { FeaturedVideoControlsProps } from "../../../model/types";

import { styles } from "../../styles/featured-video.styles";

export function FeaturedVideoControls({
  videos,
  selectedIndex,
  onMove,
  onSelect,
}: FeaturedVideoControlsProps) {
  const palette = useFeedPalette();

  return (
    <View style={styles.controls}>
      <Pressable
        accessibilityLabel="Предыдущее видео"
        accessibilityRole="button"
        onPress={() => onMove(-1)}
        style={styles.arrow}
      >
        <ArrowLeft color={colors.textPrimary} size={sizes.iconSm} />
      </Pressable>

      <View style={styles.indicators}>
        {videos.map((video, index) => {
          const active = selectedIndex === index;

          return (
            <Pressable
              accessibilityLabel={video.title}
              accessibilityRole="button"
              accessibilityState={{ selected: active }}
              key={video.id}
              onPress={() => onSelect(index)}
              style={styles.indicator}
            >
              <View
                style={[
                  styles.indicatorDot,
                  active && styles.indicatorDotActive,
                  {
                    backgroundColor: active
                      ? palette.accent
                      : colors.graphite400,
                  },
                ]}
              />
            </Pressable>
          );
        })}
      </View>

      <Pressable
        accessibilityLabel="Следующее видео"
        accessibilityRole="button"
        onPress={() => onMove(1)}
        style={styles.arrow}
      >
        <ArrowRight color={colors.textPrimary} size={sizes.iconSm} />
      </Pressable>
    </View>
  );
}
