import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../styles/discovery-card.module.scss";

export function DiscoveryVideoCardSkeleton() {
  return (
    <div aria-hidden="true">
      <Skeleton className={`${styles.thumbnail} ${styles.shimmer}`} />
      <div className={styles.details}>
        <Skeleton className={styles.avatar} />
        <div className={styles.copy}>
          <Skeleton className={styles.titleLine} />
          <Skeleton className={styles.authorLine} />
          <Skeleton className={styles.authorLine} />
        </div>
      </div>
    </div>
  );
}

export function ShortCardSkeleton() {
  return (
    <div aria-hidden="true" className={styles.shortThumbnail}>
      <Skeleton className={`${styles.shortPlaceholder} ${styles.shimmer}`} />
      <div className={styles.shortCopy}>
        <Skeleton className={styles.titleLine} />
        <Skeleton className={styles.authorLine} />
      </div>
    </div>
  );
}
