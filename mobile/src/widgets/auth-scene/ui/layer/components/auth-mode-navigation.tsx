import { usePathname, useRouter } from "expo-router";
import { Pressable, Text, View } from "react-native";

import { styles } from "../../styles/auth-scene.styles";

const routes = [
  { href: "/auth/login", label: "Вход" },
  { href: "/auth/register", label: "Регистрация" },
] as const;

export function AuthModeNavigation() {
  const pathname = usePathname();
  const router = useRouter();

  return (
    <View accessibilityLabel="Вход и регистрация" style={styles.modes}>
      {routes.map(({ href, label }) => {
        const isActive = pathname === href;

        return (
          <Pressable
            accessibilityRole="link"
            accessibilityState={{ selected: isActive }}
            key={href}
            onPress={() => router.push(href)}
            style={[styles.mode, isActive && styles.modeActive]}
          >
            <Text style={[styles.modeText, isActive && styles.modeTextActive]}>{label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}
