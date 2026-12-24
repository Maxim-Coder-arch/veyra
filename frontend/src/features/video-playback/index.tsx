"use client";

import { useLayoutEffect, useRef } from "react";

import { useAttachPlayer } from "./player-host";
import type { PlaybackVideo } from "./session-player";
import styles from "./player-host.module.scss";

export { SessionPlayer } from "./session-player";
export { PlayerHost } from "./player-host";

export function VideoPlayback({ id, viewerId, title, poster, source, nextVideoId }: PlaybackVideo) {
  const slot = useRef<HTMLDivElement>(null);
  const attach = useAttachPlayer();

  useLayoutEffect(() => {
    if (slot.current) return attach(slot.current, { id, viewerId, title, poster, source, nextVideoId });
  }, [attach, id, viewerId, title, poster, source, nextVideoId]);

  return <div aria-hidden="true" className={styles.slot} ref={slot} />;
}
