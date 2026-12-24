import { useQuery } from "@tanstack/react-query";

import { useRouter } from "expo-router";

import { ArrowRight, BarChart3, Clapperboard, Eye, MessageSquare, VideoOff, } from "lucide-react-native";

import { Pressable, ScrollView, Text, View, } from "react-native";

import { categoriesOptions } from "@/entities/category";

import { channelOptions, statsOptions } from "@/entities/channel";

import { studioVideosOptions } from "@/entities/video/studio";

import { colors, sizes } from "@/shared/config/theme";

import { useCurrentUser } from "@/shared/model/auth";

import { WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { StudioChannelCard } from "@/widgets/studio-channel-card";

import { StudioVideoTable } from "@/widgets/studio-video-table";

import { styles } from "../styles/studio.styles";

const statsItems = [
  { key: "videosCount", label: "Видео", icon: Clapperboard },
  { key: "totalViews", label: "Всего просмотров", icon: Eye },
  { key: "commentsCount", label: "Комментарии", icon: MessageSquare },
  { key: "averageViews", label: "Просмотров на видео", icon: BarChart3 },
] as const;

const numberFormat = new Intl.NumberFormat("ru-RU", {
  maximumFractionDigits: 2,
});

export function StudioOverview() {
  const router = useRouter();
  const userId = useCurrentUser().data?.id ?? "";
  const channel = useQuery(channelOptions(userId));
  const stats = useQuery(statsOptions(userId));
  const videos = useQuery(
    studioVideosOptions(userId, {
      page: 1,
      pageSize: 5,
      sort: "date_desc",
    }),
  );
  const categories = useQuery(categoriesOptions);

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <View style={styles.header}>
        <Text style={workspace.title}>Обзор канала</Text>
        <Text style={workspace.muted}>
          Статистика, оформление и последние публикации.
        </Text>
      </View>

      {channel.isPending ? (
        <WorkspaceLoading label="Загрузка канала" rows={2} />
      ) : channel.isError ? (
        <WorkspaceError
          error={channel.error}
          onRetry={() => void channel.refetch()}
        />
      ) : (
        <StudioChannelCard channel={channel.data} />
      )}

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>Статистика</Text>
        {stats.isPending ? (
          <WorkspaceLoading label="Загрузка статистики" rows={1} />
        ) : stats.isError ? (
          <WorkspaceError
            error={stats.error}
            onRetry={() => void stats.refetch()}
          />
        ) : (
          <View style={styles.stats}>
            {statsItems.map(({ key, label, icon: Icon }) => (
              <View key={key} style={styles.stat}>
                <View style={styles.statLabel}>
                  <Icon color={colors.lime500} size={sizes.iconSm} />
                  <Text style={styles.statLabelText}>{label}</Text>
                </View>
                <Text style={styles.statValue}>
                  {numberFormat.format(stats.data[key])}
                </Text>
              </View>
            ))}
          </View>
        )}
      </View>

      <View style={workspace.panel}>
        <View style={workspace.row}>
          <Text style={workspace.sectionTitle}>Последние видео</Text>
          <Pressable
            accessibilityRole="button"
            onPress={() => router.push("/studio/content")}
            style={({ pressed }) => [
              workspace.button,
              pressed && workspace.buttonPressed,
            ]}
          >
            <Text style={workspace.buttonText}>Весь контент</Text>
            <ArrowRight color={colors.textPrimary} size={sizes.iconSm} />
          </Pressable>
        </View>

        {videos.isPending ? (
          <WorkspaceLoading label="Загрузка видео" />
        ) : videos.isError ? (
          <WorkspaceError
            error={videos.error}
            onRetry={() => void videos.refetch()}
          />
        ) : videos.data.items.length ? (
          <>
            {categories.isError && (
              <WorkspaceError
                error={categories.error}
                onRetry={() => void categories.refetch()}
              />
            )}
            <StudioVideoTable
              categories={categories.data ?? []}
              items={videos.data.items}
            />
          </>
        ) : (
          <View style={styles.empty}>
            <VideoOff color={colors.textSecondary} size={sizes.iconXl} />
            <Text style={styles.emptyTitle}>
              На канале пока нет видео
            </Text>
            <Text style={workspace.muted}>
              Здесь появятся последние публикации канала.
            </Text>
          </View>
        )}
      </View>
    </ScrollView>
  );
}
