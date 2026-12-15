import { useRouter } from "expo-router";
import { ArrowUpRight, AudioLines } from "lucide-react-native";
import type { PropsWithChildren } from "react";
import { Pressable, ScrollView, Text, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { colors, sizes } from "@/shared/config/theme";

import { AuthArtwork } from "./components/auth-artwork";
import { AuthModeNavigation } from "./components/auth-mode-navigation";

import { styles } from "../styles/auth-scene.styles";

export function AuthScene({ children }: PropsWithChildren) {
  const router = useRouter();
  const insets = useSafeAreaInsets();

  return (
    <View style={styles.scene}>
      <ScrollView
        contentContainerStyle={[
          styles.content,
          { paddingTop: insets.top, paddingBottom: insets.bottom + 40 },
        ]}
        keyboardShouldPersistTaps="handled"
        showsVerticalScrollIndicator={false}
      >
        <View style={styles.topbar}>
          <Pressable
            accessibilityLabel="Veyra — главная"
            accessibilityRole="link"
            onPress={() => router.push("/")}
            style={styles.brand}
          >
            <View style={styles.brandIcon}>
              <AudioLines color={colors.textInverse} size={sizes.iconMd} />
            </View>
            <Text style={styles.brandText}>Veyra</Text>
          </Pressable>

          <Pressable
            accessibilityRole="link"
            onPress={() => router.push("/")}
            style={styles.back}
          >
            <Text style={styles.backText}>На главную</Text>
            <ArrowUpRight color={colors.textSecondary} size={sizes.iconSm} />
          </Pressable>
        </View>

        <AuthArtwork />

        <View style={styles.workspace}>
          <View style={styles.inner}>
            <AuthModeNavigation />
            {children}
          </View>
        </View>
      </ScrollView>
    </View>
  );
}
