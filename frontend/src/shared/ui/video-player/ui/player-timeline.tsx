import { useState, type CSSProperties, type PointerEvent } from "react";

import { formatTime } from "../model/manifest";
import type { useVideoPlayback } from "../model/use-video-playback";
import styles from "./video-player.module.scss";

export function PlayerTimeline({ playback, disabled }: {
  playback: ReturnType<typeof useVideoPlayback>;
  disabled: boolean;
}) {
  const { time, duration, buffered, seekable, seek } = playback;
  const [preview, setPreview] = useState<number | null>(null);
  const inactive = disabled || !seekable || duration <= 0;
  const percent = (position: number) => duration > 0 ? Math.min(100, 100 * position / duration) : 0;

  function previewTime(event: PointerEvent<HTMLInputElement>) {
    if (inactive) return;
    const rect = event.currentTarget.getBoundingClientRect();
    if (rect.width > 0) setPreview(Math.min(1, Math.max(0, (event.clientX - rect.left) / rect.width)));
  }

  return (
    <div className={styles.timeline}>
      <div aria-hidden="true" className={styles.track}>
        {buffered.map(({ start, end }, index) => (
          <span className={styles.buffered} key={index}
            style={{ insetInlineStart: `${percent(start)}%`, inlineSize: `${percent(end) - percent(start)}%` }} />
        ))}
        <span className={styles.progress} style={{ inlineSize: `${percent(time)}%` }} />
      </div>
      {preview !== null && !inactive && (
        <output aria-hidden="true" className={styles.timePreview} style={{ "--preview": `${preview * 100}%` } as CSSProperties}>
          {formatTime(preview * duration)}
        </output>
      )}
      <input aria-label="Позиция воспроизведения" aria-valuetext={`${formatTime(time)} из ${formatTime(duration)}`}
        disabled={inactive} max={duration || 1} min={0} step="0.1" type="range"
        onInput={(event) => seek(Number(event.currentTarget.value))}
        onPointerMove={previewTime} onPointerDown={previewTime}
        onPointerLeave={() => setPreview(null)} onPointerUp={() => setPreview(null)}
        onPointerCancel={() => setPreview(null)} value={Math.min(time, duration)} />
    </div>
  );
}
