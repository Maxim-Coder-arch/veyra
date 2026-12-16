import { useRouter } from "expo-router";
import { LogOut, Settings, Tv, User } from "lucide-react-native";
import { useState } from "react";
import { Modal, Pressable, StyleSheet, Text, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { colors, sizes, spacing } from "@/shared/config/theme";
import { useLogoutMutation, type AuthUser } from "@/shared/model/auth";

import { AccountAvatar } from "./account-avatar";

import { styles } from "../../styles/app-header.styles";

const menuLinks = [
  { href: "/profile", label: "Профиль", icon: User },
  { href: "/channel", label: "Мой канал", icon: Tv },
  { href: "/settings", label: "Настройки", icon: Settings },
] as const;

export function AccountPopover({ user }: { user: AuthUser }) {
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const [isOpen, setIsOpen] = useState(false);
  const logoutMutation = useLogoutMutation();

  function close() {
    setIsOpen(false);
  }

  function navigate(href: (typeof menuLinks)[number]["href"]) {
    close();
    router.push(href);
  }

  async function handleLogout() {
    if (logoutMutation.isPending) return;

    try {
      await logoutMutation.mutateAsync();
    } catch {
      // Сессия очищается в onSettled мутации даже при ошибке запроса.
    } finally {
      close();
    }
  }

  return (
    <>
      <Pressable
        accessibilityLabel="Меню аккаунта"
        accessibilityRole="button"
        accessibilityState={{ expanded: isOpen }}
        onPress={() => setIsOpen(true)}
        style={({ pressed }) => [
          styles.accountTrigger,
          pressed && styles.iconButtonPressed,
        ]}
      >
        <AccountAvatar user={user} />
      </Pressable>

      <Modal
        animationType="fade"
        onRequestClose={close}
        transparent
        visible={isOpen}
      >
        <View style={styles.modalRoot}>
          <Pressable
            accessibilityLabel="Закрыть меню аккаунта"
            accessibilityRole="button"
            onPress={close}
            style={StyleSheet.absoluteFill}
          />

          <View
            style={[
              styles.popover,
              { top: insets.top + spacing[14], right: spacing[4] },
            ]}
          >
            <View style={styles.popoverIdentity}>
              <AccountAvatar large user={user} />

              <View style={styles.popoverText}>
                <Text numberOfLines={1} style={styles.popoverName}>
                  {user.displayName}
                </Text>
                <Text numberOfLines={1} style={styles.popoverUsername}>
                  @{user.username}
                </Text>
              </View>
            </View>

            <View style={styles.popoverDivider} />

            {menuLinks.map(({ href, label, icon: Icon }) => (
              <Pressable
                accessibilityRole="menuitem"
                key={href}
                onPress={() => navigate(href)}
                style={({ pressed }) => [
                  styles.menuItem,
                  pressed && styles.menuItemPressed,
                ]}
              >
                <Icon color={colors.textSecondary} size={sizes.iconMd} />
                <Text style={styles.menuItemText}>{label}</Text>
              </Pressable>
            ))}

            <View style={styles.popoverDivider} />

            <Pressable
              accessibilityRole="menuitem"
              disabled={logoutMutation.isPending}
              onPress={handleLogout}
              style={({ pressed }) => [
                styles.menuItem,
                pressed && styles.menuItemPressed,
              ]}
            >
              <LogOut color={colors.error} size={sizes.iconMd} />
              <Text style={[styles.menuItemText, styles.menuItemDanger]}>
                {logoutMutation.isPending ? "Выходим…" : "Выйти"}
              </Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </>
  );
}
