import { VideoCard } from "@/entities/video";
import { FeedState } from "@/shared/ui/feed-state/FeedState";

import styles from "./VideoFeed.module.css";

const skeletons = [0, 1, 2, 3, 4, 5, 6, 7];

function CardSkeleton() {
  return (
    <div className={styles.skeletonCard} aria-hidden="true">
      <div className={`${styles.skeletonBlock} ${styles.skeletonCover}`} />
      <div className={styles.skeletonBody}>
        <div className={`${styles.skeletonBlock} ${styles.skeletonAvatar}`} />
        <div className={styles.skeletonText}>
          <div className={`${styles.skeletonBlock} ${styles.lineWide}`} />
          <div className={`${styles.skeletonBlock} ${styles.line}`} />
          <div className={`${styles.skeletonBlock} ${styles.lineShort}`} />
        </div>
      </div>
    </div>
  );
}

export function VideoFeed({
  videos,
  isLoading = false,
  error = null,
  hasMore = false,
  isLoadingMore = false,
  onLoadMore,
  onRetry,
  emptyTitle = "Здесь пока ничего нет",
  emptyDescription = "Попробуйте выбрать другую категорию или загляните в ленту позже.",
}) {
  if (error) {
    return (
      <div className={styles.grid}>
        <FeedState
          tone="error"
          title="Не получилось загрузить видео"
          description={error}
          actionLabel={onRetry ? "Попробовать ещё раз" : undefined}
          onAction={onRetry}
        />
      </div>
    );
  }

  if (isLoading) {
    return (
      <div className={styles.grid} aria-busy="true">
        {skeletons.map((item) => (
          <CardSkeleton key={item} />
        ))}
        <span className={styles.srOnly}>Загружаем видеоролики…</span>
      </div>
    );
  }

  if (videos.length === 0) {
    return (
      <div className={styles.grid}>
        <FeedState title={emptyTitle} description={emptyDescription} />
      </div>
    );
  }

  return (
    <div>
      <div className={styles.grid}>
        {videos.map((video) => (
          <VideoCard key={video.id} video={video} />
        ))}

        {isLoadingMore
          ? skeletons.slice(0, 4).map((item) => (
              <CardSkeleton key={`more-${item}`} />
            ))
          : null}
      </div>

      {hasMore && onLoadMore ? (
        <div className={styles.footer}>
          <button
            type="button"
            className={styles.loadMore}
            onClick={onLoadMore}
            disabled={isLoadingMore}
          >
            {isLoadingMore ? "Загружаем…" : "Показать ещё"}
          </button>
        </div>
      ) : null}
    </div>
  );
}
