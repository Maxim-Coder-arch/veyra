"use client";

import { useQuery } from "@tanstack/react-query";
import { useRef, useState } from "react";

import { preferencesResource } from "@/entities/user-settings";
import type { VideoFeedSource } from "@/entities/video";
import { ApiError } from "@/shared/api/http";
import { ShortVideoPlayer, VideoPlayer, type StreamFailure, type VideoPlayerProps } from "@/shared/ui/video-player";

import { playbackSessionOptions } from "./playback-session";
import { useViewProgress } from "./use-view-progress";

const RECOVERY_COOLDOWN_MS = 30_000;

export interface PlaybackVideo {
  id: string;
  viewerId: string | null;
  title: string;
  poster: string | null;
  source?: VideoFeedSource;
  nextVideoId?: string;
}

type SessionPlayerProps = PlaybackVideo & Pick<VideoPlayerProps, "autoPlay" | "mini" | "miniControls" | "onActivityChange" | "onEnded"> & {
  variant?: "shorts";
  startAt?: number;
  onPositionSaved?: (time: number) => void;
};

export function SessionPlayer({
  id, viewerId, title, poster, source, mini, miniControls, onActivityChange, variant, startAt, onPositionSaved, autoPlay, onEnded,
}: SessionPlayerProps) {
  const session = useQuery(playbackSessionOptions(id, viewerId, source));
  const { data: preferences } = useQuery({ ...preferencesResource.options(viewerId ?? ""), enabled: Boolean(viewerId && onEnded) });
  const autoplayNext = preferences?.autoplayNextVideo ?? session.data?.preferences?.autoplayNextVideo;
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

  const playerProps = {
    autoPlay,
    onEnded: !mini && autoplayNext ? onEnded : undefined,
    continuityKey: id,
    error,
    loading: session.isPending || session.isFetching,
    onPlayingChange: setPlaying,
    onRetry: () => {
      lastRecovery.current = Date.now();
      void session.refetch({ cancelRefetch: false });
    },
    onStreamFailure: recover,
    poster,
    source: session.data,
    title,
  };

  if (variant === "shorts") {
    return <ShortVideoPlayer {...playerProps} onPositionSaved={onPositionSaved} startAt={startAt} />;
  }

  return (
    <VideoPlayer
      {...playerProps}
      link={`/video/${encodeURIComponent(id)}`}
      mini={mini}
      miniControls={miniControls}
      onActivityChange={onActivityChange}
    />
  );
}
