"use client";

import { useQuery } from "@tanstack/react-query";
import { useCallback, useEffect, useRef, useState, type ComponentProps, type PointerEvent } from "react";

import { preferencesResource } from "@/entities/user-settings";
import { DiscoveryVideoCard, ShortCard } from "@/entities/video";
import { useAppReducedMotion } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { InlinePreview } from "@/shared/ui/video-player";

import { playbackSessionOptions } from "./playback-session";

const HOVER_DELAY_MS = 550;
const PREVIEW_TIMEOUT_MS = 8_000;

function PreviewMedia({ videoId, viewerId, sound, onStop }: {
  videoId: string; viewerId: string; sound: boolean; onStop: () => void;
}) {
  const options = playbackSessionOptions(videoId, viewerId, "Feed");
  const session = useQuery({
    ...options,
    queryKey: ["card-preview", ...options.queryKey],
    gcTime: 60_000,
    staleTime: 30_000,
    refetchOnMount: true,
  });

  return session.data && session.data.expiresAt > Date.now() && <InlinePreview src={session.data.src} sound={sound} onStop={onStop} />;
}

function useVideoCardPreview(videoId: string) {
  const { data: user } = useCurrentUser();
  const viewerId = user?.id ?? "";
  const { data: preferences } = useQuery(preferencesResource.options(viewerId));
  const reducedMotion = useAppReducedMotion();
  const enabled = Boolean(viewerId && preferences?.autoplayPreviews && !reducedMotion);
  const timer = useRef<number | undefined>(undefined);
  const [active, setActive] = useState(false);
  const stop = useCallback(() => {
    window.clearTimeout(timer.current);
    setActive(false);
  }, []);

  useEffect(() => {
    if (!enabled) stop();
    return () => window.clearTimeout(timer.current);
  }, [enabled, stop, videoId]);

  useEffect(() => {
    if (!active) return;
    function handleVisibility() { if (document.hidden) stop(); }
    const timeout = window.setTimeout(stop, PREVIEW_TIMEOUT_MS);
    document.addEventListener("visibilitychange", handleVisibility);
    return () => {
      document.removeEventListener("visibilitychange", handleVisibility);
      window.clearTimeout(timeout);
    };
  }, [active, stop]);

  if (!enabled) return undefined;
  return {
    content: active && <PreviewMedia key={videoId} videoId={videoId} viewerId={viewerId}
      onStop={stop} sound={preferences?.previewSoundEnabled ?? false} />,
    onPointerEnter: (event: PointerEvent<HTMLDivElement>) => {
      if (event.pointerType === "mouse" && !document.hidden) {
        timer.current = window.setTimeout(() => setActive(true), HOVER_DELAY_MS);
      }
    },
    onPointerLeave: stop,
  };
}

export function DiscoveryVideoWithPreview(props: ComponentProps<typeof DiscoveryVideoCard>) {
  const preview = useVideoCardPreview(props.video.videoId);
  return <DiscoveryVideoCard {...props} preview={preview} />;
}

export function ShortWithPreview(props: ComponentProps<typeof ShortCard>) {
  const preview = useVideoCardPreview(props.video.videoId);
  return <ShortCard {...props} preview={preview} />;
}
