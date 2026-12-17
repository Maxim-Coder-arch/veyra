import { ArrowLeft, ArrowRight } from "lucide-react";

import type { FeaturedVideoControlsProps } from "../../../model/types";

import styles from "../../styles/featured-video.module.scss";

export const FeaturedVideoControls = ({
  videos,
  selectedIndex,
  onMove,
  onSelect,
}: FeaturedVideoControlsProps) => (
  <div className={styles.controls} aria-label="Слайды" role="group">
    <button
      aria-label="Предыдущее видео"
      className={styles.arrow}
      onClick={() => onMove(-1)}
      type="button"
    >
      <ArrowLeft aria-hidden="true" />
    </button>

    <div className={styles.indicators}>
      {videos.map(({ id, title }, index) => (
        <button
          aria-label={title}
          aria-pressed={selectedIndex === index}
          className={styles.indicator}
          key={id}
          onClick={() => onSelect(index)}
          type="button"
        />
      ))}
    </div>

    <button
      aria-label="Следующее видео"
      className={styles.arrow}
      onClick={() => onMove(1)}
      type="button"
    >
      <ArrowRight aria-hidden="true" />
    </button>
  </div>
);