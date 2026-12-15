import type { TrendingVideoGridProps } from "../../model/types";

import { TrendingVideoCard } from "./components/trending-video-card";

import styles from "../styles/trending-video-grid.module.scss";

export function TrendingVideoGrid({
  id,
  title,
  description,
  videos,
}: TrendingVideoGridProps) {
  return (
    <section aria-labelledby={`${id}-title`} className={styles.section}>
      <header className={styles.heading}>
        <h2 className={styles.title} id={`${id}-title`}>
          {title}
        </h2>

        {description && <p className={styles.description}>{description}</p>}
      </header>

      <ul className={styles.grid}>
        {videos.map((video) => (
          <li key={video.id}>
            <TrendingVideoCard video={video} />
          </li>
        ))}
      </ul>
    </section>
  );
}
