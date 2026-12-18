import { ChevronDown } from "lucide-react";

import type { Quality } from "../model/types";
import styles from "./video-player.module.scss";

export function QualitySelect({ qualities, value, onChange }: {
  qualities: Quality[];
  value: number;
  onChange: (height: number) => void;
}) {
  if (qualities.length === 0) return null;

  return (
    <label className={styles.quality}>
      <select aria-label="Качество видео" value={value} onChange={(event) => onChange(Number(event.target.value))}>
        <option value={-1}>Авто</option>
        {qualities.map(({ height }) => <option key={height} value={height}>{height}p</option>)}
      </select>
      <ChevronDown aria-hidden="true" />
    </label>
  );
}
