import { useQuery } from "@tanstack/react-query";
import { Image } from "expo-image";
import { useFocusEffect } from "expo-router";
import { useCallback, useState } from "react";
import { StyleSheet, View } from "react-native";

import { playbackOptions } from "@/entities/video/api/playback";
import type { PlaybackSource } from "@/entities/video/model/public-video";
import { colors } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { NativePlayer } from "./native-player";

export function SessionPlayer(props: {
  id: string; viewer: string | null; source: PlaybackSource; poster: string | null;
}) {
  const [focused, setFocused] = useState(false);
  useFocusEffect(useCallback(() => {
    setFocused(true);
    return () => setFocused(false);
  }, []));

  return focused ? <ActiveSession {...props} /> : <View style={styles.frame}>
    <Image source={getMediaSource(props.poster)} style={StyleSheet.absoluteFill} contentFit="contain" />
  </View>;
}

function ActiveSession({ id, viewer, source, poster }: Parameters<typeof SessionPlayer>[0]) {
  const session = useQuery(playbackOptions(viewer, id, source));
  const retry = () => void session.refetch();
  if (session.isError) return <View style={styles.frame}><WorkspaceError error={session.error} onRetry={retry} /></View>;
  if (!session.data || session.isFetching) return <View style={styles.frame}>
    <Image source={getMediaSource(poster)} style={StyleSheet.absoluteFill} contentFit="contain" />
    <WorkspaceLoading label="Подготовка видео" rows={0} />
  </View>;

  return <NativePlayer key={session.data.id} videoId={id} sessionId={session.data.id} expiresAt={session.data.expiresAt}
    uri={session.data.uri} retry={retry} />;
}

const styles = StyleSheet.create({
  frame: { width: "100%", aspectRatio: 16 / 9, backgroundColor: colors.black, justifyContent: "center" },
});
