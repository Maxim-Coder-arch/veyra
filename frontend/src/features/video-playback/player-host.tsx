"use client";

import { usePathname, useRouter } from "next/navigation";
import { createContext, useCallback, useContext, useLayoutEffect, useRef, useState, type ReactNode } from "react";

import { useCurrentUser } from "@/shared/model/auth";

import { PlayerSurface } from "./player-surface";
import type { PlaybackVideo } from "./session-player";

type AttachSlot = (element: HTMLElement, video: PlaybackVideo) => () => void;

interface ActivePlayer {
  instance: symbol;
  video: PlaybackVideo;
  slot: { element: HTMLElement } | null;
  started: boolean;
  autoPlay: boolean;
  retained: boolean;
}

const PlayerContext = createContext<AttachSlot | null>(null);

export function useAttachPlayer() {
  const attach = useContext(PlayerContext);
  if (!attach) throw new Error("VideoPlayback must be rendered inside PlayerHost");
  return attach;
}

function watchVideoId(pathname: string) {
  const segment = /^\/video\/([^/]+)\/?$/.exec(pathname)?.[1];
  if (!segment) return null;
  try {
    return decodeURIComponent(segment).toLowerCase();
  } catch {
    return segment.toLowerCase();
  }
}

export function PlayerHost({ children }: { children: ReactNode }) {
  const [active, setActive] = useState<ActivePlayer | null>(null);
  const pendingAutoPlay = useRef<string | null>(null);
  const router = useRouter();
  const pathname = usePathname();
  const watchId = watchVideoId(pathname);
  const shorts = pathname === "/shorts" || pathname.startsWith("/shorts/");
  const viewer = useCurrentUser();
  const instance = active?.instance;

  const attach = useCallback<AttachSlot>((element, video) => {
    if (watchId !== video.id.toLowerCase()) return () => undefined;

    const slot = { element };
    const autoPlay = pendingAutoPlay.current === watchId;
    pendingAutoPlay.current = null;
    const newInstance = Symbol();
    setActive((current) => {
      if (current?.video.id.toLowerCase() === watchId && current.video.viewerId === video.viewerId) {
        return { ...current, video, slot, retained: false };
      }
      return { instance: newInstance, video, slot, autoPlay, started: false, retained: false };
    });

    return () => setActive((current) => current?.slot === slot ? { ...current, slot: null } : current);
  }, [watchId]);

  const onActivityChange = useCallback((started: boolean) => {
    setActive((current) => current && current.instance === instance && current.started !== started
      ? { ...current, started }
      : current);
  }, [instance]);

  const playNext = useCallback(() => {
    const next = active?.video.nextVideoId;
    if (!active?.slot || !next || pendingAutoPlay.current || watchVideoId(window.location.pathname) !== watchId) return;

    pendingAutoPlay.current = next.toLowerCase();
    router.push(`/video/${encodeURIComponent(next)}`);
  }, [active, router, watchId]);

  const close = useCallback(() => {
    setActive((current) => current?.instance === instance ? null : current);
  }, [instance]);

  const discard = active !== null && (
    shorts ||
    (!viewer.isPending && active.video.viewerId !== (viewer.data?.id ?? null)) ||
    (watchId !== null && watchId !== active.video.id.toLowerCase()) ||
    (watchId === null && !active.retained && !active.started)
  );
  const mode = watchId ? active?.slot ? "inline" : "hidden" : "mini";

  useLayoutEffect(() => {
    if (discard) {
      close();
    } else if (mode === "mini") {
      setActive((current) => current && current.instance === instance && !current.retained
        ? { ...current, retained: true }
        : current);
    }
  }, [close, discard, instance, mode]);

  return (
    <PlayerContext.Provider value={attach}>
      {children}
      {active && !discard && (
        <PlayerSurface
          key={`${active.video.viewerId ?? "guest"}:${active.video.id.toLowerCase()}`}
          autoPlay={active.autoPlay}
          mode={mode}
          onEnded={mode === "inline" ? playNext : undefined}
          onActivityChange={onActivityChange}
          onClose={close}
          slot={active.slot?.element ?? null}
          video={active.video}
        />
      )}
    </PlayerContext.Provider>
  );
}
