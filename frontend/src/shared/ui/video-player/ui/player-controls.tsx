import { Maximize, Minimize, Pause, PictureInPicture2, Play, Settings2, Volume1, Volume2, VolumeX } from "lucide-react";
import type { MouseEvent } from "react";

import { formatTime } from "../model/manifest";
import type { useDisplayModes } from "../model/use-display-modes";
import type { useVideoPlayback } from "../model/use-video-playback";
import { PlayerTimeline } from "./player-timeline";
import styles from "./video-player.module.scss";

export function PlayerControls({ playback, modes, disabled, hidden, mini, settingsOpen, onSettings }: {
  playback: ReturnType<typeof useVideoPlayback>;
  modes: ReturnType<typeof useDisplayModes>;
  disabled: boolean;
  hidden: boolean;
  mini: boolean;
  settingsOpen: boolean;
  onSettings: (event: MouseEvent<HTMLButtonElement>) => void;
}) {
  const { time, duration, volume, muted, paused } = playback;
  const playLabel = paused ? "Воспроизвести" : "Пауза";
  const muteLabel = muted ? "Включить звук" : "Выключить звук";
  const fullscreenLabel = modes.fullscreen ? "Выйти из полноэкранного режима" : "Во весь экран";
  const pipLabel = modes.pip ? "Закрыть картинку в картинке" : "Картинка в картинке";
  const VolumeIcon = muted ? VolumeX : volume < 0.5 ? Volume1 : Volume2;

  return (
    <div aria-hidden={hidden || undefined} className={styles.controls} inert={hidden}>
      <PlayerTimeline disabled={disabled} playback={playback} />
      <div className={styles.controlRow}>
        <button aria-label={playLabel} className={styles.glassButton} disabled={disabled}
          onClick={playback.togglePlayback} title={playLabel} type="button">
          {paused ? <Play aria-hidden="true" /> : <Pause aria-hidden="true" />}
        </button>
        {!mini && <div className={styles.volume}>
          <button aria-label={muteLabel} className={styles.glassButton} disabled={disabled}
            onClick={playback.toggleMuted} title={muteLabel} type="button"><VolumeIcon aria-hidden="true" /></button>
          <input aria-label="Громкость" aria-valuetext={`${Math.round((muted ? 0 : volume) * 100)}%`}
            disabled={disabled} max={1} min={0} onChange={(event) => playback.changeVolume(Number(event.target.value))}
            step="0.05" type="range" value={muted ? 0 : volume} />
        </div>}
        <span className={styles.time}>{formatTime(time)} / {formatTime(duration)}</span>
        {!mini && <div className={styles.rightControls}>
          <button aria-expanded={settingsOpen} aria-haspopup="menu" aria-label="Настройки плеера"
            className={styles.glassButton} disabled={disabled} onClick={onSettings} title="Настройки плеера" type="button">
            <Settings2 aria-hidden="true" />
          </button>
          {modes.canPip && <button aria-label={pipLabel} aria-pressed={modes.pip} className={styles.glassButton}
            disabled={disabled} onClick={() => void modes.togglePip()} title={pipLabel} type="button">
            <PictureInPicture2 aria-hidden="true" />
          </button>}
          {modes.canFullscreen && <button aria-label={fullscreenLabel} aria-pressed={modes.fullscreen} className={styles.glassButton}
            onClick={() => void modes.toggleFullscreen()} title={fullscreenLabel} type="button">
            {modes.fullscreen ? <Minimize aria-hidden="true" /> : <Maximize aria-hidden="true" />}
          </button>}
        </div>}
      </div>
    </div>
  );
}
