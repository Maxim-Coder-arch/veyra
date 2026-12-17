import { VideoCardSkeleton } from "@/entities/video";
import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../styles/main-page-skeleton.module.scss";

const placeholderCards = ["first", "second", "third", "fourth", "fifth"];

export function MainPageSkeleton() {
  return (
    <div aria-busy="true" aria-label="Загрузка ленты" role="status">
      <Skeleton className={styles.hero} />

      <div className={styles.collection}>
        <Skeleton className={styles.heading} />
        <div className={styles.cards}>
          {placeholderCards.map((card) => <VideoCardSkeleton key={card} />)}
        </div>
      </div>
    </div>
  );
}
