import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../styles/video-page.module.scss";

export const VideoPageSkeleton = () => (
  <article aria-busy="true" aria-label="Загрузка страницы видео" className={styles.page} role="status">
    <Skeleton className={styles.player} />
    <Skeleton className={styles.titlePlaceholder} />
    <Skeleton className={styles.metaPlaceholder} />
  </article>
);
