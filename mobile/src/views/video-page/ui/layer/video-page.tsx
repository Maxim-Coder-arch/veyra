import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { Pressable, ScrollView, Text, View } from "react-native";

import { availabilityOptions, watchOptions } from "@/entities/video/api/watch";
import { formatCount, formatDate } from "@/entities/video/model/presentation";
import type { PlaybackSource } from "@/entities/video/model/public-video";
import { SessionPlayer } from "@/features/video-playback/session-player";
import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import { WatchComments } from "@/widgets/watch-comments";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { styles } from "../styles/video-page.styles";
import { WatchActions } from "./watch-actions";
import { WatchRelated } from "./watch-related";

export function VideoPage({ id, source }: { id: string; source: PlaybackSource }) {
  const auth = useCurrentUser();
  const viewer = auth.data?.id ?? null;
  const query = useQuery(watchOptions(viewer, id, auth.isSuccess));
  const availability = useQuery(availabilityOptions(viewer, id, Boolean(query.data)));
  const [expanded, setExpanded] = useState(false);

  if (auth.isError) return <WorkspaceError error={auth.error} onRetry={() => void auth.refetch()} />;
  if (query.isPending || (query.data && availability.isPending)) return <WorkspaceLoading label="Загрузка видео" />;
  if (!query.data || !availability.data) {
    const error = query.error ?? availability.error;
    if (error instanceof ApiError && [401, 403, 404].includes(error.status))
      return <Text accessibilityRole="alert" style={styles.empty}>Видео недоступно.</Text>;
    return <WorkspaceError error={error} onRetry={() => void (!query.data ? query.refetch() : availability.refetch())} />;
  }

  const page = query.data;
  const publishedAt = availability.data.publishedAt;
  const canPlay = availability.data.isReadyForPlayback && Boolean(publishedAt && Date.parse(publishedAt) <= Date.now());

  return <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
    {canPlay ? <SessionPlayer key={`${viewer ?? "guest"}:${id}`} id={id} viewer={viewer} source={source} poster={page.video.thumbnailUrl} />
      : <Text style={styles.empty}>Видео ещё не опубликовано или обрабатывается.</Text>}
    <View style={styles.body}>
      <Text accessibilityRole="header" style={styles.title}>{page.video.title}</Text>
      <Text style={styles.metaText}>{formatCount.format(page.video.viewsCount)} просм.
        {publishedAt ? ` · ${formatDate.format(new Date(publishedAt))}` : ""}</Text>
      <WatchActions key={viewer ?? "guest"} authorId={availability.data.authorId} page={page} viewer={viewer} />
      {page.video.description.trim() && <View style={styles.description}>
        <Text style={styles.descriptionText} numberOfLines={expanded ? undefined : 3}>{page.video.description}</Text>
        <Pressable accessibilityRole="button" accessibilityState={{ expanded }} style={styles.button}
          onPress={() => setExpanded(!expanded)}>
          <Text style={styles.actionText}>{expanded ? "Свернуть" : "Показать полностью"}</Text>
        </Pressable>
      </View>}
      {canPlay && <WatchComments key={viewer ?? "guest"} count={page.commentsCount} video={id} viewer={viewer} />}
      {canPlay && <WatchRelated videoId={id} viewer={viewer} />}
    </View>
  </ScrollView>;
}
