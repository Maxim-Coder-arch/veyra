import { VideoCardSkeleton } from "@/entities/video";
import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../styles/search-page.module.scss";

const placeholderCards = ["first", "second", "third", "fourth"];

export function SearchPageSkeleton() {
  return (
    <section aria-busy="true" aria-label="Загрузка результатов поиска" className={styles.page} role="status">
      <Skeleton className={styles.titlePlaceholder} />
      <div className={styles.grid}>
        {placeholderCards.map((card) => <VideoCardSkeleton key={card} />)}
      </div>
    </section>
  );
}
