import { Maximize, Minimize, Pause, Play, Volume2, VolumeX } from "lucide-react";

import { formatTime } from "../model/manifest";
import type { useVideoPlayback } from "../model/use-video-playback";
import { QualitySelect } from "./quality-select";
import styles from "./video-player.module.scss";

export function PlayerControls({ playback, fullscreen, onFullscreen, disabled }: {
  playback: ReturnType<typeof useVideoPlayback>;
  fullscreen: boolean;
  onFullscreen: () => void;
  disabled: boolean;
}) {
  const { time, duration, volume, muted, paused, quality, qualities } = playback;
  const playLabel = paused ? "Воспроизвести" : "Пауза";
  const muteLabel = muted ? "Включить звук" : "Выключить звук";
  const fullscreenLabel = fullscreen ? "Выйти из полноэкранного режима" : "Во весь экран";

  return (
    <div className={styles.controls}>
      <input
        aria-label="Позиция воспроизведения"
        aria-valuetext={`${formatTime(time)} из ${formatTime(duration)}`}
        className={styles.timeline}
        disabled={disabled || duration === 0}
        max={duration || 1}
        min={0}
        onChange={(event) => playback.seek(Number(event.target.value))}
        step="0.1"
        type="range"
        value={Math.min(time, duration)}
      />
      <div className={styles.controlRow}>
        <button aria-label={playLabel} disabled={disabled} onClick={playback.togglePlayback} title={playLabel} type="button">
          {paused ? <Play aria-hidden="true" /> : <Pause aria-hidden="true" />}
        </button>
        <div className={styles.volume}>
          <button aria-label={muteLabel} onClick={playback.toggleMuted} title={muteLabel} type="button">
            {muted ? <VolumeX aria-hidden="true" /> : <Volume2 aria-hidden="true" />}
          </button>
          <input
            aria-label="Громкость"
            aria-valuetext={`${Math.round((muted ? 0 : volume) * 100)}%`}
            max={1}
            min={0}
            onChange={(event) => playback.changeVolume(Number(event.target.value))}
            step="0.05"
            type="range"
            value={muted ? 0 : volume}
          />
        </div>
        <span className={styles.time}>{formatTime(time)} / {formatTime(duration)}</span>
        <div className={styles.rightControls}>
          <QualitySelect qualities={qualities} value={quality} onChange={playback.selectQuality} />
          <button aria-label={fullscreenLabel} onClick={onFullscreen} title={fullscreenLabel} type="button">
            {fullscreen ? <Minimize aria-hidden="true" /> : <Maximize aria-hidden="true" />}
          </button>
        </div>
      </div>
    </div>
  );
}
