import { useRouter } from "expo-router";
import { AudioLines } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../../styles/app-header.styles";

export function HeaderBrand() {
  const router = useRouter();
  const palette = useFeedPalette();

  return (
    <Pressable
      accessibilityLabel="Veyra — главная"
      accessibilityRole="link"
      onPress={() => router.push("/")}
      style={styles.brand}
    >
      <View style={[styles.brandMark, { backgroundColor: palette.accent }]}>
        <AudioLines color={colors.textInverse} size={sizes.iconSm} />
      </View>

      <Text style={styles.brandText}>Veyra</Text>
    </Pressable>
  );
}
