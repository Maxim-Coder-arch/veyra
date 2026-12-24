import { useInfiniteQuery, useQuery } from "@tanstack/react-query";
import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { ArrowLeft } from "lucide-react-native";
import { Pressable, ScrollView, Text, View } from "react-native";

import { publicChannelOptions } from "@/entities/channel";
import { VideoCard } from "@/entities/video";
import { channelVideosOptions } from "@/entities/video/api/feed";
import { uniqueVideos } from "@/entities/video/model/feed-page";
import { formatCount, presentVideo } from "@/entities/video/model/presentation";
import type { VideoContentType } from "@/entities/video/model/public-video";
import { colors, sizes, spacing } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { useAdaptiveGrid } from "@/shared/lib/use-adaptive-grid";
import { useFeedPalette } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { styles } from "../styles/creator-page.styles";

export function PublicCreatorPage({ id }: { id: string }) {
  const auth = useCurrentUser();
  const viewer = auth.data?.id ?? null;
  const query = useQuery({ ...publicChannelOptions(viewer, id), enabled: auth.isSuccess });
  const router = useRouter();
  const { accent } = useFeedPalette();

  if (auth.isError) return <WorkspaceError error={auth.error} onRetry={() => void auth.refetch()} />;
  if (query.isPending) return <WorkspaceLoading label="Загрузка канала" />;
  if (!query.data) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  const channel = query.data;

  return <ScrollView contentContainerStyle={styles.content}>
    <Pressable accessibilityRole="button" style={styles.back} onPress={() => router.canGoBack() ? router.back() : router.replace("/")}>
      <ArrowLeft color={colors.textSecondary} size={sizes.iconMd} /><Text style={styles.backText}>Назад</Text>
    </Pressable>
    <View style={styles.profile}>
      <Image source={getMediaSource(channel.avatarUrl)} style={styles.avatar} />
      <View style={styles.profileText}>
        <Text style={styles.name}>{channel.name}</Text>
        <Text style={[styles.channel, { color: accent }]}>@{channel.slug} · {formatCount.format(channel.subscribersCount)} подписчиков</Text>
        {channel.description && <Text style={styles.description}>{channel.description}</Text>}
      </View>
    </View>
    <ChannelPublications id={id} viewer={viewer} type="Video" />
    <ChannelPublications id={id} viewer={viewer} type="Short" />
  </ScrollView>;
}

function ChannelPublications({ id, viewer, type }: { id: string; viewer: string | null; type: VideoContentType }) {
  const { handleLayout, itemWidth } = useAdaptiveGrid({ gap: spacing[3], minItemWidth: type === "Short" ? sizes.shortCardWidth : sizes.videoCardWidth });
  const query = useInfiniteQuery(channelVideosOptions(viewer, id, type));
  const videos = uniqueVideos(query.data?.pages.flatMap(({ items }) => items.map(({ video }) => video)) ?? []);
  return <View style={styles.section}>
    <Text accessibilityRole="header" style={styles.sectionTitle}>{type === "Short" ? "Shorts" : "Видео"}</Text>
    {query.isPending && <WorkspaceLoading label="Загрузка публикаций" rows={1} />}
    {!query.isPending && !query.isError && !videos.length && <Text style={styles.description}>Публикаций пока нет.</Text>}
    <View style={[styles.grid, { gap: spacing[3] }]} onLayout={handleLayout}>
      {videos.map((video) => <View key={video.videoId} style={{ width: itemWidth || "100%" }}>
        <VideoCard video={presentVideo(video)} href={`/video/${video.videoId}?source=Channel`} />
      </View>)}
    </View>
    {query.isError
      ? <WorkspaceError error={query.error} onRetry={() => void (query.isFetchNextPageError
        ? query.fetchNextPage({ cancelRefetch: false }) : query.refetch())} />
      : query.hasNextPage && <Pressable accessibilityRole="button" style={styles.more} disabled={query.isFetching}
        onPress={() => void query.fetchNextPage({ cancelRefetch: false })}>
        <Text style={styles.backText}>{query.isFetchingNextPage ? "Загрузка…" : "Ещё публикации"}</Text>
      </Pressable>}
  </View>;
}
