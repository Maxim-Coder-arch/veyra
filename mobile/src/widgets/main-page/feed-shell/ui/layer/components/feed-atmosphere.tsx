import { LinearGradient } from "expo-linear-gradient";
import { View } from "react-native";

import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../../styles/feed-shell.styles";

export function FeedAtmosphere() {
  const palette = useFeedPalette();

  return (
    <View pointerEvents="none" style={styles.atmospheres}>
      <LinearGradient
        colors={[palette.ambient, "transparent"]}
        end={{ x: 0.5, y: 1 }}
        start={{ x: 0.5, y: 0 }}
        style={styles.layer}
      />

      <LinearGradient
        colors={[palette.decoration[2], "transparent"]}
        end={{ x: 0, y: 1 }}
        start={{ x: 1, y: 0 }}
        style={[styles.layer, styles.glow]}
      />

      <LinearGradient
        colors={["transparent", palette.ambient]}
        end={{ x: 0.5, y: 1 }}
        start={{ x: 0.5, y: 0 }}
        style={[styles.layer, styles.floor]}
      />
    </View>
  );
}
