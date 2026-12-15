import { Image } from "expo-image";
import { LinearGradient } from "expo-linear-gradient";
import { Text, View } from "react-native";

import { gradients } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";

import { styles } from "../../styles/auth-scene.styles";

export function AuthArtwork() {
  return (
    <View style={styles.artwork}>
      <Image
        contentFit="cover"
        source={resolveMedia("/media/after-dark.webp")}
        style={styles.artworkImage}
        transition={200}
      />

      <LinearGradient
        colors={gradients.overlayTop}
        end={{ x: 0.5, y: 1 }}
        pointerEvents="none"
        start={{ x: 0.5, y: 0 }}
        style={styles.artworkGradient}
      />

      <LinearGradient
        colors={gradients.overlayBottom}
        end={{ x: 0.5, y: 1 }}
        pointerEvents="none"
        start={{ x: 0.5, y: 0 }}
        style={styles.artworkGradient}
      />

      <View style={styles.caption}>
        <Text style={styles.captionTitle}>Ночной город</Text>
        <Text style={styles.captionAuthor}>Марк Левин</Text>
      </View>
    </View>
  );
}
