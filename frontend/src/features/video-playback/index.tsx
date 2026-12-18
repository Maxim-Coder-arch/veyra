"use client";

import { useQuery } from "@tanstack/react-query";
import { useRef, useState } from "react";

import type { VideoFeedSource } from "@/entities/video";
import { ApiError } from "@/shared/api/http";
import { VideoPlayer, type StreamFailure } from "@/shared/ui/video-player";

import { playbackSessionOptions } from "./playback-session";
import { useViewProgress } from "./use-view-progress";

const RECOVERY_COOLDOWN_MS = 30_000;

export function VideoPlayback({ id, viewerId, title, poster, source }: {
  id: string;
  viewerId: string | null;
  title: string;
  poster: string | null;
  source?: VideoFeedSource;
}) {
  const session = useQuery(playbackSessionOptions(id, viewerId, source));
  const lastRecovery = useRef(0);
  const [playing, setPlaying] = useState(false);

  useViewProgress(id, session.data?.sessionId ?? null, playing);

  function recover(failure: StreamFailure) {
    if (failure !== "expired" && failure !== "segment-forbidden" && failure !== "native-network") return false;
    if (session.isError || Date.now() - lastRecovery.current < RECOVERY_COOLDOWN_MS) return false;

    lastRecovery.current = Date.now();
    void session.refetch({ cancelRefetch: false });
    return true;
  }

  const unavailable = session.error instanceof ApiError && [401, 403, 404].includes(session.error.status);
  const error = session.isError
    ? unavailable ? "Видео сейчас недоступно для воспроизведения." : "Не удалось подключить видео."
    : null;

  return (
    <VideoPlayer
      continuityKey={id}
      error={error}
      loading={session.isPending || session.isFetching}
      onPlayingChange={setPlaying}
      onRetry={() => {
        lastRecovery.current = Date.now();
        void session.refetch({ cancelRefetch: false });
      }}
      onStreamFailure={recover}
      poster={poster}
      source={session.data}
      title={title}
    />
  );
}
