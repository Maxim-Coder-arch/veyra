import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../styles/video-card.module.scss";

export function VideoCardSkeleton() {
  return (
    <div aria-hidden="true" className={styles.card}>
      <Skeleton className={`${styles.thumbnail} ${styles.thumbnailPlaceholder}`} />
      <div className={styles.details}>
        <Skeleton className={styles.titlePlaceholder} />
        <Skeleton className={styles.metaPlaceholder} />
      </div>
    </div>
  );
}
