import { Image } from "expo-image";
import { Play } from "lucide-react-native";
import { View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";

import { styles } from "../../styles/download-hero.styles";

export function DevicePreview() {
  return (
    <View accessibilityElementsHidden style={styles.visual}>
      <View style={styles.monitor}>
        <View style={styles.monitorTop}>
          <View style={styles.monitorBrand}>
            <Play
              color={colors.textInverse}
              fill={colors.textInverse}
              size={sizes.iconXs}
            />
          </View>
        </View>
        <View style={styles.monitorScreen}>
          <Image
            contentFit="cover"
            source={resolveMedia("above-the-clouds")}
            style={styles.screenImage}
          />
          <View style={styles.play}>
            <Play
              color={colors.textPrimary}
              fill={colors.textPrimary}
              size={sizes.iconMd}
            />
          </View>
        </View>
      </View>

      <View style={styles.phone}>
        <View style={styles.phoneScreen}>
          <Image
            contentFit="cover"
            source={resolveMedia("rain")}
            style={styles.screenImage}
          />
        </View>
      </View>
    </View>
  );
}
