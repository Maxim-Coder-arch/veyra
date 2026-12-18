import { useQuery } from "@tanstack/react-query";
import { Image } from "expo-image";
import { usePathname, useRouter } from "expo-router";
import { ArrowUpRight, Clapperboard, LayoutDashboard, Settings2, } from "lucide-react-native";
import type { PropsWithChildren } from "react";
import { Pressable, ScrollView, Text, View, } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { channelOptions } from "@/entities/channel";
import { colors, sizes } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { getInitials } from "@/shared/lib/user-initials";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { styles } from "../styles/studio-shell.styles";

const navigation = [
  { href: "/studio", label: "Обзор", icon: LayoutDashboard },
  { href: "/studio/content", label: "Контент", icon: Clapperboard },
  { href: "/studio/settings", label: "Настройки канала", icon: Settings2 },
] as const;

export function StudioShell({ children }: PropsWithChildren) {
  const insets = useSafeAreaInsets();
  const pathname = usePathname();
  const router = useRouter();
  const { data: user, isPending } = useCurrentUser();
  const { data: channel } = useQuery(channelOptions(user?.id ?? ""));
  const active = navigation.find(
    ({ href }) =>
      href === pathname ||
      (href !== "/studio" && pathname.startsWith(`${href}/`)),
  );
  const avatar = getMediaSource(channel?.avatarUrl);
  const name =
    channel?.name || user?.displayName || user?.username || "";
  const editing =
    active?.href === "/studio/content" && pathname !== active.href;

  return (
    <View style={[styles.shell, { paddingTop: insets.top }]}>
      <View style={styles.header}>
        <View style={styles.brandRow}>
          <View style={styles.mark}>
            <Clapperboard color={colors.textInverse} size={sizes.iconMd} />
          </View>
          <Text style={styles.brand}>
            Veyra <Text style={styles.brandStrong}>Studio</Text>
          </Text>
        </View>

        <Pressable
          accessibilityLabel="Вернуться в Veyra"
          accessibilityRole="button"
          onPress={() => router.replace("/")}
          style={({ pressed }) => [
            styles.exit,
            pressed && workspace.iconButtonPressed,
          ]}
        >
          <ArrowUpRight color={colors.textSecondary} size={sizes.iconMd} />
        </Pressable>
      </View>

      {!isPending && user && (
        <View style={styles.identity}>
          <View style={styles.avatar}>
            {avatar ? (
              <Image
                contentFit="cover"
                source={avatar}
                style={styles.avatarImage}
                transition={150}
              />
            ) : (
              <Text style={styles.avatarInitials}>
                {getInitials(name, user.username)}
              </Text>
            )}
          </View>
          <View style={styles.identityText}>
            <Text numberOfLines={1} style={styles.identityName}>
              {name}
            </Text>
            <Text numberOfLines={1} style={styles.identitySlug}>
              @{channel?.slug ?? user.username}
            </Text>
          </View>
        </View>
      )}

      <ScrollView
        contentContainerStyle={styles.navigation}
        horizontal
        showsHorizontalScrollIndicator={false}
      >
        {navigation.map(({ href, label, icon: Icon }) => {
          const isActive = active?.href === href;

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

      <View style={styles.body}>
        {isPending ? (
          <View style={styles.guest}>
            <WorkspaceLoading label="Проверка сессии" />
          </View>
        ) : user ? (
          <>
            {editing && (
              <Text style={[styles.detail, styles.guest]}>
                Контент / Редактирование
              </Text>
            )}
            {children}
          </>
        ) : (
          <View style={styles.guest}>
            <View style={workspace.panel}>
              <Text style={workspace.sectionTitle}>
                Войдите в Veyra Studio
              </Text>
              <Text style={workspace.muted}>
                Управление каналом и видео доступно после входа в аккаунт.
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
                  <Text style={workspace.primaryText}>
                    Войти в Veyra
                  </Text>
                </Pressable>
              </View>
            </View>
          </View>
        )}
      </View>

      <View style={{ height: insets.bottom }} />
    </View>
  );
}
