import { Download } from "lucide-react-native";
import { Linking, Pressable, Text, View, } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import type { DownloadPlatform } from "../../../model/platforms.data";

import { styles } from "../../styles/download-platforms.styles";

export function PlatformCard({
  name,
  details,
  icon: Icon,
  href,
}: DownloadPlatform) {
  return (
    <View accessibilityLabel={name} style={styles.card}>
      <View style={styles.icon}>
        <Icon color={colors.lime500} size={sizes.iconMd} />
      </View>

      <View style={styles.info}>
        <Text style={styles.name}>{name}</Text>
        <Text style={styles.details}>{details}</Text>
      </View>

      {href ? (
        <Pressable
          accessibilityLabel={`Скачать Veyra для ${name}`}
          accessibilityRole="button"
          onPress={() => void Linking.openURL(href)}
          style={({ pressed }) => [
            styles.download,
            pressed && { opacity: 0.8 },
          ]}
        >
          <Download color={colors.textInverse} size={sizes.iconSm} />
          <Text style={styles.downloadText}>Скачать</Text>
        </Pressable>
      ) : (
        <Text style={styles.status}>Сборка недоступна</Text>
      )}
    </View>
  );
}
