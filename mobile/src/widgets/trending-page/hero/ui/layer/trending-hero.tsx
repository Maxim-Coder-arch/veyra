import { Image } from "expo-image";
import { LinearGradient } from "expo-linear-gradient";
import { Text, View } from "react-native";

import { gradients } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/trending-hero.styles";

export function TrendingHero() {
  const palette = useFeedPalette();

  return (
    <View style={styles.hero}>
      <Image
        contentFit="cover"
        source={resolveMedia("/media/after-dark.webp")}
        style={styles.image}
      />

      <LinearGradient
        colors={gradients.overlayTop}
        locations={[0, 1]}
        style={styles.overlay}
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
            Discover your next favorite
          </Text>
        </View>

        <Text style={styles.title}>Открой для себя новое</Text>

        <Text style={styles.description}>
          Самое заметное за неделю: новые маршруты, городские истории и кадры,
          которые набирают обороты прямо сейчас.
        </Text>
      </View>
    </View>
  );
}
