import { useInfiniteQuery, useQuery } from "@tanstack/react-query";
import { Image } from "expo-image";
import { useLocalSearchParams, useRouter } from "expo-router";
import { useEffect, useRef } from "react";
import { ActivityIndicator, FlatList, Pressable, Text, View, useWindowDimensions, type LayoutChangeEvent } from "react-native";

import { VideoCard, VideoCardSkeleton } from "@/entities/video";
import { homeFeedOptions, homeTrendingOptions } from "@/entities/video/api/feed";
import { uniqueVideos } from "@/entities/video/model/feed-page";
import { formatCount, presentVideo } from "@/entities/video/model/presentation";
import type { VideoCardDto } from "@/entities/video/model/public-video";
import { sizes, spacing } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError } from "@/shared/ui/workspace";
import { HorizontalSection } from "@/widgets/main-page/collections";

import { styles } from "../styles/main-page.styles";

export function MainPage() {
  const auth = useCurrentUser();
  const viewer = auth.data?.id ?? null;
  const feed = useInfiniteQuery(homeFeedOptions(viewer, auth.isSuccess));
  const trending = useQuery(homeTrendingOptions(auth.isSuccess));
  const router = useRouter();
  const { section } = useLocalSearchParams<{ section?: string }>();
  const { width } = useWindowDimensions();
  const list = useRef<FlatList<VideoCardDto>>(null);
  const offsets = useRef<Record<string, number>>({});
  const page = feed.data?.pages[0];
  const shorts = uniqueVideos(page?.shorts.map(({ video }) => video).filter((video) => video.contentType === "Short") ?? []);
  const popular = uniqueVideos(trending.data?.videos.items.flatMap(({ video }) =>
    video?.contentType === "Video" ? [video] : []) ?? []);
  const videos = uniqueVideos(feed.data?.pages.flatMap(({ items }) =>
    items.map(({ video }) => video).filter((video) => video.contentType === "Video")) ?? [],
    popular.map(({ videoId }) => videoId));
  const authors = trending.data?.authors.items.flatMap(({ channel }) => channel ? [channel] : []) ?? [];
  const columns = width >= sizes.videoCardWidth * 3 ? 2 : 1;

  useEffect(() => {
    if (!section) list.current?.scrollToOffset({ offset: 0 });
    else if (offsets.current[section] !== undefined) list.current?.scrollToOffset({ offset: offsets.current[section] });
  }, [section]);

  function anchor(name: string) {
    return (event: LayoutChangeEvent) => {
      offsets.current[name] = event.nativeEvent.layout.y;
      if (section === name) list.current?.scrollToOffset({ offset: offsets.current[name] });
    };
  }

  if (auth.isError) return <WorkspaceError error={auth.error} onRetry={() => void auth.refetch()} />;
  if (auth.isPending || feed.isPending) return <View accessibilityLabel="Загрузка ленты" style={styles.loading}>
    <VideoCardSkeleton /><VideoCardSkeleton />
  </View>;
  if (!page) return <WorkspaceError error={feed.error} onRetry={() => void feed.refetch()} />;

  function loadMore() {
    if (feed.hasNextPage && !feed.isFetching) void feed.fetchNextPage({ cancelRefetch: false });
  }

  const header = <View style={styles.header}>
    {shorts.length > 0 && <View onLayout={anchor("shorts")}>
      <HorizontalSection id="shorts" title="Shorts" variant="short">
        {shorts.map((video) => <View key={video.videoId} style={styles.shortCard}>
          <VideoCard video={presentVideo(video)} href={`/video/${video.videoId}?source=Feed`} />
        </View>)}
      </HorizontalSection>
    </View>}
    {popular.length > 0 && <HorizontalSection id="popular" title="Сейчас в тренде">
      {popular.map((video) => <View key={video.videoId} style={styles.horizontalCard}>
        <VideoCard video={presentVideo(video)} href={`/video/${video.videoId}?source=Feed`} />
      </View>)}
    </HorizontalSection>}
    {authors.length > 0 && <View onLayout={anchor("creators")}>
      <HorizontalSection id="creators" title="Авторы в тренде" variant="creator">
        {authors.map((channel) => <Pressable key={channel.id} accessibilityRole="link" style={styles.author}
          onPress={() => router.push(`/authors/${channel.id}`)}>
          <Image source={getMediaSource(channel.avatarUrl)} style={styles.avatar} />
          <Text style={styles.label} numberOfLines={2}>{channel.name}</Text>
          <Text style={styles.meta}>{formatCount.format(channel.subscribersCount)} подписчиков</Text>
        </Pressable>)}
      </HorizontalSection>
    </View>}
    {section === "creators" && !authors.length && <View onLayout={anchor("creators")}>
      <HorizontalSection id="creators" title="Авторы в тренде">
        <Text style={styles.meta}>{trending.isPending ? "Загружаем авторов…" : "Подборка авторов пока недоступна."}</Text>
      </HorizontalSection>
    </View>}
    {section === "shorts" && !shorts.length && <View onLayout={anchor("shorts")}>
      <HorizontalSection id="shorts" title="Shorts"><Text style={styles.meta}>В ленте пока нет Shorts.</Text></HorizontalSection>
    </View>}
    <View onLayout={anchor("discover")} style={styles.heading}>
      <Text accessibilityRole="header" style={styles.title}>
        {page.mode === "Personalized" ? "Для вас" : "Популярное"}
      </Text>
    </View>
  </View>;

  return <FlatList
    key={[viewer, columns].join(":")}
    ref={list}
    data={videos}
    numColumns={columns}
    keyExtractor={(video) => video.videoId}
    contentContainerStyle={styles.content}
    ListHeaderComponent={header}
    ListEmptyComponent={<Text style={styles.empty}>В ленте пока нет обычных видео.</Text>}
    renderItem={({ item }) => <View style={styles.item}>
      <VideoCard video={presentVideo(item)} href={`/video/${item.videoId}?source=Feed`} />
    </View>}
    refreshing={feed.isRefetching}
    onRefresh={() => { void feed.refetch(); void trending.refetch(); }}
    onEndReached={() => { if (!feed.isFetchNextPageError) loadMore(); }}
    onEndReachedThreshold={0.45}
    ListFooterComponent={feed.isFetchNextPageError || feed.isRefetchError
      ? <WorkspaceError error={feed.error} onRetry={feed.isFetchNextPageError ? loadMore : () => void feed.refetch()} />
      : feed.isFetchingNextPage ? <ActivityIndicator accessibilityLabel="Загрузка следующей страницы" /> : undefined}
  />;
}
