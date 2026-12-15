import { Image } from "expo-image";
import { LinearGradient } from "expo-linear-gradient";
import { View } from "react-native";

import { gradients } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";

import { styles } from "../styles/editorial-image.styles";

export function EditorialImage({ src }: { src: string }) {
  return (
    <View style={styles.image}>
      <Image
        contentFit="cover"
        source={resolveMedia(src)}
        style={styles.picture}
        transition={200}
      />

      <LinearGradient
        colors={gradients.overlayBottom}
        end={{ x: 0, y: 1 }}
        locations={[0, 0.45, 1]}
        start={{ x: 0, y: 0 }}
        style={styles.overlay}
      />
    </View>
  );
}
