"use client";

import { CircleAlert, LoaderCircle, Play, RotateCcw } from "lucide-react";
import { useEffect, useRef, useState } from "react";

import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";

import type { VideoPlayerProps } from "../model/types";
import { useVideoPlayback } from "../model/use-video-playback";
import { PlayerControls } from "./player-controls";
import styles from "./video-player.module.scss";

const CONTROLS_IDLE_MS = 2500;

export function VideoPlayer(props: VideoPlayerProps) {
  const { source, title, poster, loading, error, onRetry } = props;
  const playback = useVideoPlayback(props);
  const reducedMotion = useAppReducedMotion();
  const containerRef = useRef<HTMLDivElement>(null);
  const idleTimer = useRef<number | undefined>(undefined);
  const [controlsVisible, setControlsVisible] = useState(true);
  const [fullscreen, setFullscreen] = useState(false);

  const problem = error ?? playback.error;
  const busy = loading || (playback.buffering && !playback.paused);
  const showControls = controlsVisible || playback.paused || Boolean(problem);

  useEffect(() => {
    const onFullscreenChange = () => setFullscreen(document.fullscreenElement === containerRef.current);
    document.addEventListener("fullscreenchange", onFullscreenChange);
    return () => document.removeEventListener("fullscreenchange", onFullscreenChange);
  }, []);

  useEffect(() => {
    if (!playback.paused) {
      idleTimer.current = window.setTimeout(() => setControlsVisible(false), CONTROLS_IDLE_MS);
    }
    return () => window.clearTimeout(idleTimer.current);
  }, [playback.paused]);

  function revealControls() {
    window.clearTimeout(idleTimer.current);
    setControlsVisible(true);
    idleTimer.current = window.setTimeout(() => setControlsVisible(false), CONTROLS_IDLE_MS);
  }

  async function toggleFullscreen() {
    const container = containerRef.current;
    const video = playback.videoRef.current as (HTMLVideoElement & { webkitEnterFullscreen?: () => void }) | null;

    try {
      if (document.fullscreenElement === container) {
        await document.exitFullscreen();
      } else if (container?.requestFullscreen && document.fullscreenEnabled) {
        await container.requestFullscreen();
      } else if (video?.readyState) {
        video.webkitEnterFullscreen?.();
      }
    } catch {
      if (video?.readyState) {
        try { video.webkitEnterFullscreen?.(); } catch { return; }
      }
    }
  }

  return (
    <div
      aria-label={`Видеоплеер — ${title}`}
      className={styles.player}
      data-controls={showControls}
      data-reduced-motion={reducedMotion}
      onPointerMove={(event) => { if (event.pointerType === "mouse") revealControls(); }}
      onPointerLeave={() => setControlsVisible(false)}
      ref={containerRef}
      role="group"
    >
      <video
        aria-label={title}
        className={styles.video}
        onClick={() => {
          if (!showControls) {
            revealControls();
          } else if (!loading && !problem) {
            void playback.togglePlayback();
          }
        }}
        playsInline
        poster={poster ?? undefined}
        preload="metadata"
        ref={playback.videoRef}
      />
      {!loading && problem ? (
        <div className={styles.message}>
          <CircleAlert aria-hidden="true" />
          <p role="alert">{problem}</p>
          {(source || onRetry) && (
            <button onClick={onRetry ?? playback.retry} type="button">
              <RotateCcw aria-hidden="true" /> Повторить
            </button>
          )}
        </div>
      ) : busy ? (
        <div className={styles.message} role="status">
          <LoaderCircle aria-hidden="true" className={styles.spinner} />
          <span>{loading ? "Подключаем видео…" : "Буферизация…"}</span>
        </div>
      ) : playback.paused && source ? (
        <button
          aria-label="Начать воспроизведение"
          className={styles.centerPlay}
          onClick={playback.togglePlayback}
          type="button"
        >
          <Play aria-hidden="true" />
        </button>
      ) : null}
      {(source || loading) && (
        <PlayerControls
          disabled={!source || Boolean(problem) || Boolean(loading)}
          fullscreen={fullscreen}
          onFullscreen={toggleFullscreen}
          playback={playback}
        />
      )}
    </div>
  );
}
