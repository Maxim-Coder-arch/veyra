import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../styles/video-page.module.scss";

export function VideoPageSkeleton() {
  return (
    <article aria-busy="true" aria-label="Загрузка страницы видео" className={styles.page} role="status">
      <div className={styles.player}><Skeleton className={styles.playerPlaceholder} /></div>
      <div className={styles.information}>
        <div className={styles.details}>
          <Skeleton className={styles.titlePlaceholder} />
          <Skeleton className={styles.metaPlaceholder} />
        </div>
      </div>
    </article>
  );
}
