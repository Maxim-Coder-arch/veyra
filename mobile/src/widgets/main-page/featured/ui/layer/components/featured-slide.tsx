import { Image } from "expo-image";
import { LinearGradient } from "expo-linear-gradient";
import { Play } from "lucide-react-native";
import { Text, View } from "react-native";

import { VideoLink } from "@/entities/video";
import { colors, gradients, sizes } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import type { FeaturedSlideProps } from "../../../model/types";

import { styles } from "../../styles/featured-video.styles";

export function FeaturedSlide({ video, width }: FeaturedSlideProps) {
  const palette = useFeedPalette();

  return (
    <View style={[styles.slide, { width }]}>
      <Image
        contentFit="cover"
        source={resolveMedia(video.image)}
        style={styles.image}
        transition={250}
      />

      <LinearGradient
        colors={gradients.overlayHorizontal}
        end={{ x: 1, y: 0 }}
        locations={[0, 1]}
        start={{ x: 0, y: 0 }}
        style={styles.overlay}
      />

      <LinearGradient
        colors={gradients.overlayBottom}
        end={{ x: 0, y: 1 }}
        locations={[0, 0.45, 1]}
        start={{ x: 0, y: 0 }}
        style={styles.overlay}
      />

      <View style={styles.content}>
        <View style={styles.kicker}>
          <View style={[styles.kickerLine, { backgroundColor: palette.accent }]} />
          <Text style={[styles.kickerText, { color: palette.accent }]}>
            В центре внимания
          </Text>
        </View>

        <Text style={styles.title}>{video.title}</Text>

        <Text style={styles.description}>{video.description}</Text>

        <VideoLink
          accessibilityLabel={`Смотреть ${video.title}`}
          href={`/video/${video.id}`}
          style={[styles.watch, { backgroundColor: palette.accent }]}
        >
          <Play color={colors.textInverse} fill={colors.textInverse} size={sizes.iconSm} />
          <Text style={[styles.watchText, { color: colors.textInverse }]}>
            Смотреть
          </Text>
        </VideoLink>
      </View>
    </View>
  );
}
