"use client";

import { usePathname } from "next/navigation";
import { createContext, useCallback, useContext, useLayoutEffect, useState, type ReactNode } from "react";

import { useCurrentUser } from "@/shared/model/auth";

import { PlayerSurface } from "./player-surface";
import type { PlaybackVideo } from "./session-player";

type AttachSlot = (element: HTMLElement, video: PlaybackVideo) => () => void;

const PlayerContext = createContext<AttachSlot | null>(null);

export function useAttachPlayer() {
  const attach = useContext(PlayerContext);
  if (!attach) throw new Error("VideoPlayback must be rendered inside PlayerHost");
  return attach;
}

function playerKey(video: PlaybackVideo) {
  return `${video.viewerId ?? "guest"}:${video.id}`;
}

export function PlayerHost({ children }: { children: ReactNode }) {
  const [active, setActive] = useState<PlaybackVideo | null>(null);
  const [slot, setSlot] = useState<{ element: HTMLElement; key: string } | null>(null);
  const [started, setStarted] = useState<string | null>(null);
  const [miniKey, setMiniKey] = useState<string | null>(null);
  const pathname = usePathname();
  const viewer = useCurrentUser();
  const watchId = /^\/video\/([^/]+)\/?$/.exec(pathname)?.[1]?.toLowerCase();
  const key = active ? playerKey(active) : null;

  const attach = useCallback<AttachSlot>((element, video) => {
    const key = playerKey(video);
    setSlot({ element, key });
    setActive(video);
    return () => setSlot((current) => current?.element === element ? null : current);
  }, []);

  const onActivityChange = useCallback((hasStarted: boolean) => {
    setStarted((current) => hasStarted ? key : current === key ? null : current);
  }, [key]);

  const invalid = active !== null && (
    (!viewer.isPending && active.viewerId !== (viewer.data?.id ?? null)) ||
    Boolean(watchId && watchId !== active.id.toLowerCase()) ||
    (!watchId && started !== key && miniKey !== key)
  );

  useLayoutEffect(() => {
    if (invalid) {
      setMiniKey(null);
      setActive((current) => current && playerKey(current) === key ? null : current);
    } else {
      setMiniKey(watchId ? null : key);
    }
  }, [invalid, key, watchId]);

  return (
    <PlayerContext.Provider value={attach}>
      {children}
      {active && !invalid && (
        <PlayerSurface
          key={key}
          mode={watchId ? slot?.key === key ? "inline" : "hidden" : "mini"}
          onActivityChange={onActivityChange}
          onClose={() => {
            setMiniKey(null);
            setStarted(null);
            setActive(null);
          }}
          slot={slot?.key === key ? slot.element : null}
          video={active}
        />
      )}
    </PlayerContext.Provider>
  );
}
