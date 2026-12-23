"use client";

import { useEffect, useRef, useState } from "react";

import { connectHls } from "../model/hls-source";
import styles from "./inline-preview.module.scss";

export function InlinePreview({ src, sound, onStop }: { src: string; sound: boolean; onStop: () => void }) {
  const ref = useRef<HTMLVideoElement>(null);
  const [playing, setPlaying] = useState(false);

  useEffect(() => {
    const video = ref.current;
    if (!video) return;

    video.muted = !sound || Array.from(document.querySelectorAll("video")).some((other) =>
      other !== video && !other.paused && !other.muted && other.volume > 0);
    let active = true;
    async function play() {
      if (!video) return;
      try {
        await video.play();
      } catch {
        if (!active) return;
        video.muted = true;
        try {
          await video.play();
        } catch {
          if (active) onStop();
        }
      }
    }

    const player = connectHls(video, src, -1, false, {
      onQualities: () => undefined,
      onFailure: onStop,
      onSourceChange: () => setPlaying(false),
      onMediaSource: () => undefined,
      getStartTime: () => 0,
    });
    video.addEventListener("canplay", play);
    return () => {
      active = false;
      video.removeEventListener("canplay", play);
      player.destroy();
      video.pause();
      video.removeAttribute("src");
      video.load();
    };
  }, [src, sound, onStop]);

  return <video aria-hidden="true" className={styles.preview} data-playing={playing || undefined}
    onEnded={onStop} onPlaying={() => setPlaying(true)} playsInline preload="none" ref={ref} tabIndex={-1} />;
}
