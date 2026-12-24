import { useEvent } from "expo";
import { useFocusEffect } from "expo-router";
import { useVideoPlayer, VideoView } from "expo-video";
import { Volume2, VolumeX } from "lucide-react-native";
import { useCallback } from "react";
import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";

import { colors, radius, sizes, spacing } from "@/shared/config/theme";
import { WorkspaceError } from "@/shared/ui/workspace";

import { usePlaybackProgress } from "./use-playback-progress";

export function NativePlayer({ videoId, sessionId, uri, expiresAt, retry }: {
  videoId: string; sessionId: string; uri: string; expiresAt: number; retry: () => void;
}) {
  const player = useVideoPlayer({ uri, contentType: "hls" }, (instance) => {
    instance.timeUpdateEventInterval = 0.25;
    instance.staysActiveInBackground = false;
    instance.loop = false;
  });
  const { status, error } = useEvent(player, "statusChange", { status: player.status });
  const { muted } = useEvent(player, "mutedChange", { muted: player.muted, oldMuted: player.muted });
  usePlaybackProgress(player, videoId, sessionId, expiresAt);
  useFocusEffect(useCallback(() => () => { player.pause(); }, [player]));

  if (status === "error") return <View style={styles.frame}>
    <WorkspaceError error={error} onRetry={retry} />
  </View>;

  return <View>
    <View style={styles.frame}>
      <VideoView style={styles.video} nativeControls player={player} contentFit="contain"
        fullscreenOptions={{ enable: true }} />
      {(status === "loading" || status === "idle") &&
        <View pointerEvents="none" style={styles.loading}>
          <ActivityIndicator accessibilityLabel="Загрузка видео" color={colors.white} />
        </View>}
    </View>
    <Pressable accessibilityRole="button" accessibilityLabel={muted ? "Включить звук" : "Выключить звук"}
      onPress={() => { player.muted = !player.muted; }} style={styles.sound}>
      {muted ? <VolumeX color={colors.textPrimary} size={sizes.iconMd} /> : <Volume2 color={colors.textPrimary} size={sizes.iconMd} />}
      <Text style={styles.label}>{muted ? "Без звука" : "Звук включён"}</Text>
    </Pressable>
  </View>;
}

const styles = StyleSheet.create({
  frame: { width: "100%", aspectRatio: 16 / 9, backgroundColor: colors.black, justifyContent: "center" },
  video: { flex: 1 },
  loading: { ...StyleSheet.absoluteFillObject, alignItems: "center", justifyContent: "center" },
  sound: { minHeight: sizes.buttonLg, alignSelf: "flex-end", borderRadius: radius.md, paddingHorizontal: spacing[3],
    flexDirection: "row", alignItems: "center", gap: spacing[2] },
  label: { color: colors.textSecondary },
});
