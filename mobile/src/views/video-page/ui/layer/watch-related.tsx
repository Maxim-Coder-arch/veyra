import { useInfiniteQuery } from "@tanstack/react-query";
import { Pressable, Text, View } from "react-native";

import { VideoCard } from "@/entities/video";
import { relatedOptions } from "@/entities/video/api/watch";
import { uniqueVideos } from "@/entities/video/model/feed-page";
import { presentVideo } from "@/entities/video/model/presentation";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { styles } from "../styles/video-page.styles";

export function WatchRelated({ videoId, viewer }: { videoId: string; viewer: string | null }) {
  const query = useInfiniteQuery(relatedOptions(viewer, videoId));
  const videos = uniqueVideos(query.data?.pages.flatMap(({ items }) => items) ?? [], [videoId]);
  if (!videos.length && !query.isError && !query.isPending) return null;
  return <View style={styles.section}>
    <Text accessibilityRole="header" style={styles.heading}>Похожие видео</Text>
    {query.isPending && <WorkspaceLoading label="Загрузка рекомендаций" rows={1} />}
    {videos.map((video) => <VideoCard key={video.videoId} video={presentVideo(video)}
      href={`/video/${video.videoId}?source=Recommendations`} />)}
    {query.isError
      ? <WorkspaceError error={query.error} onRetry={() => void (query.isFetchNextPageError
        ? query.fetchNextPage({ cancelRefetch: false }) : query.refetch())} />
      : query.hasNextPage && <Pressable accessibilityRole="button" disabled={query.isFetching} style={styles.button}
        onPress={() => void query.fetchNextPage({ cancelRefetch: false })}>
        <Text style={styles.actionText}>{query.isFetchingNextPage ? "Загрузка…" : "Ещё видео"}</Text>
      </Pressable>}
  </View>;
}
