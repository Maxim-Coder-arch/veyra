import { useRouter } from "expo-router";
import { Download, Palette, Search, User } from "lucide-react-native";
import { Pressable, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { useFeedPalette, useThemeStore } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { SelectMenu } from "@/shared/ui/select-menu";

import { themeOptions } from "../../../helpers/theme-options";
import { AccountPopover } from "./account-popover";

import { styles } from "../../styles/app-header.styles";

export function HeaderActions() {
  const router = useRouter();
  const palette = useFeedPalette();
  const theme = useThemeStore((state) => state.theme);
  const setTheme = useThemeStore((state) => state.setTheme);
  const { data: user, isPending } = useCurrentUser();

  return (
    <View style={styles.actions}>
      <Pressable
        accessibilityLabel="Скачать приложение"
        accessibilityRole="button"
        onPress={() => router.push("/download")}
        style={({ pressed }) => [
          styles.iconButton,
          pressed && styles.iconButtonPressed,
        ]}
      >
        <Download color={colors.textPrimary} size={sizes.iconMd} />
      </Pressable>

      <Pressable
        accessibilityLabel="Поиск"
        accessibilityRole="button"
        onPress={() => router.push("/search")}
        style={({ pressed }) => [
          styles.iconButton,
          pressed && styles.iconButtonPressed,
        ]}
      >
        <Search color={colors.textPrimary} size={sizes.iconMd} />
      </Pressable>

      <SelectMenu
        compact
        icon={<Palette color={colors.textPrimary} size={sizes.iconMd} />}
        label="Тема оформления"
        onChange={setTheme}
        options={themeOptions}
        value={theme}
      />

      {isPending ? (
        <View style={styles.authPlaceholder} />
      ) : user ? (
        <AccountPopover user={user} />
      ) : (
        <Pressable
          accessibilityLabel="Войти"
          accessibilityRole="button"
          onPress={() => router.push("/auth/login")}
          style={({ pressed }) => [
            styles.iconButton,
            pressed && styles.iconButtonPressed,
          ]}
        >
          <User color={palette.accent} size={sizes.iconMd} />
        </Pressable>
      )}
    </View>
  );
}
