"use client";

import { AnimatePresence, motion } from "framer-motion";
import { CircleAlert, LoaderCircle, Pause, Play, RotateCcw, Volume2, VolumeX } from "lucide-react";

import { motionDuration } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";

import type { VideoPlayerProps } from "../model/types";
import { useVideoPlayback } from "../model/use-video-playback";
import styles from "./short-video-player.module.scss";

export function ShortVideoPlayer(props: VideoPlayerProps & {
  startAt?: number;
  onPositionSaved?: (time: number) => void;
}) {
  const playback = useVideoPlayback({ ...props, autoPlay: true, audioProfile: "shorts" });
  const reduced = useAppReducedMotion();
  const error = props.error ?? playback.error;
  const busy = props.loading || (playback.buffering && !playback.paused);
  const ready = Boolean(props.source && !props.loading && !error);
  const playLabel = playback.paused ? "Воспроизвести" : "Пауза";
  const volume = playback.muted ? 0 : playback.volume;
  const PlayIcon = playback.paused ? Play : Pause;
  const VolumeIcon = playback.muted ? VolumeX : Volume2;

  return (
    <div aria-label={`Shorts — ${props.title}`} className={styles.player} role="group">
      <video aria-label={props.title} muted={playback.muted} playsInline poster={props.poster ?? undefined}
        preload="metadata" ref={playback.videoRef} />

      {ready && <button aria-label={`${playLabel} видео`} className={styles.playSurface}
        data-shorts-play-surface onClick={playback.togglePlayback} type="button" />}

      <AnimatePresence initial={false}>
        {(busy || error) && (
          <motion.div animate={{ opacity: 1 }} className={styles.status} exit={{ opacity: 0 }}
            initial={{ opacity: 0 }} role={error ? "alert" : "status"}
            transition={{ duration: reduced ? 0 : motionDuration.fast }}>
            {error ? <CircleAlert aria-hidden="true" /> : <LoaderCircle aria-hidden="true" />}
            <span>{error ?? "Подключаем видео…"}</span>
            {error && <button onClick={props.error ? props.onRetry : playback.retry} type="button">
              <RotateCcw aria-hidden="true" /> Повторить
            </button>}
          </motion.div>
        )}
      </AnimatePresence>

      <AnimatePresence initial={false}>
        {ready && <motion.div animate={{ opacity: 1 }} className={styles.controls}
          exit={{ opacity: 0, pointerEvents: "none" }} initial={{ opacity: 0 }}
          transition={{ duration: reduced ? 0 : motionDuration.fast }}>
          <button aria-label={playLabel}
            onClick={playback.togglePlayback} type="button"><PlayIcon aria-hidden="true" /></button>
          <button aria-label={playback.muted ? "Включить звук" : "Выключить звук"}
            onClick={playback.toggleMuted} type="button"><VolumeIcon aria-hidden="true" /></button>
          <input aria-label="Громкость" aria-valuetext={`${Math.round(volume * 100)}%`} className={styles.volume}
            min={0} max={1} step={0.01} type="range" value={volume}
            onChange={(event) => playback.changeVolume(event.currentTarget.valueAsNumber)} />
        </motion.div>}
      </AnimatePresence>
      {ready && playback.duration > 0 &&
        <progress aria-label="Позиция воспроизведения" max={playback.duration} value={playback.time} />}
    </div>
  );
}
