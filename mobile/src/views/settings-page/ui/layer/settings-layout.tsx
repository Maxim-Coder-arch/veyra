import { usePathname, useRouter } from "expo-router";

import type { PropsWithChildren } from "react";

import { Pressable, ScrollView, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { useCurrentUser } from "@/shared/model/auth";

import { WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import { settingsSections } from "../../model/sections";

import { styles } from "../styles/settings-page.styles";

export function SettingsLayout({ children }: PropsWithChildren) {
  const { data: user, isPending } = useCurrentUser();
  const pathname = usePathname();
  const router = useRouter();
  const active =
    settingsSections.find((section) => section.href === pathname) ??
    settingsSections[0];

  return (
    <View style={styles.page}>
      <View style={styles.heading}>
        <Text style={styles.title}>Настройки</Text>
        {user && <Text style={styles.username}>@{user.username}</Text>}
      </View>

      {isPending ? (
        <View style={styles.sectionContent}>
          <WorkspaceLoading label="Загрузка настроек" />
        </View>
      ) : user ? (
        <View style={styles.layout}>
          <ScrollView
            contentContainerStyle={styles.navigation}
            horizontal
            showsHorizontalScrollIndicator={false}
          >
            {settingsSections.map(({ href, label, icon: Icon }) => {
              const isActive = href === active.href;

              return (
                <Pressable
                  accessibilityRole="tab"
                  accessibilityState={{ selected: isActive }}
                  key={href}
                  onPress={() => router.replace(href)}
                  style={({ pressed }) => [
                    styles.navLink,
                    (isActive || pressed) && styles.navLinkActive,
                  ]}
                >
                  <Icon
                    color={isActive ? colors.lime500 : colors.textSecondary}
                    size={sizes.iconSm}
                  />
                  <Text
                    style={[
                      styles.navText,
                      isActive && styles.navTextActive,
                    ]}
                  >
                    {label}
                  </Text>
                </Pressable>
              );
            })}
          </ScrollView>

          <View style={styles.content}>
            <View style={styles.sectionHeading}>
              <Text style={styles.sectionTitle}>{active.label}</Text>
              <Text style={styles.sectionDescription}>
                {active.description}
              </Text>
            </View>

            {children}
          </View>
        </View>
      ) : (
        <View style={styles.sectionContent}>
          <View style={workspace.panel}>
            <Text style={workspace.sectionTitle}>Войдите в аккаунт</Text>
            <Text style={workspace.muted}>
              Настройки доступны после входа в Veyra.
            </Text>
            <View style={workspace.actions}>
              <Pressable
                accessibilityRole="button"
                onPress={() => router.push("/auth/login")}
                style={({ pressed }) => [
                  workspace.primary,
                  pressed && workspace.primaryPressed,
                ]}
              >
                <Text style={workspace.primaryText}>Войти</Text>
              </Pressable>
            </View>
          </View>
        </View>
      )}
    </View>
  );
}
