import { VideoCard } from "@/entities/video";
import type { Video } from "@/entities/video";
import { FeedState } from "@/shared/ui/feed-state/FeedState";

import styles from "./VideoFeed.module.css";

type VideoFeedProps = {
  videos: Video[];
  isLoading?: boolean;
  error?: string | null;
  hasMore?: boolean;
  isLoadingMore?: boolean;
  onLoadMore?: () => void;
  onRetry?: () => void;
  emptyTitle?: string;
  emptyDescription?: string;
};

const skeletons = [0, 1, 2, 3, 4, 5, 6, 7];

function CardSkeleton() {
  return <div className={styles["skeleton"]} aria-hidden="true" />;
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
}: VideoFeedProps) {
  if (error) {
    return (
      <div className={styles["grid"]}>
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
      <div
        className={styles["grid"]}
        aria-busy="true"
        aria-label="Загружаем видео"
      >
        {skeletons.map((item) => (
          <CardSkeleton key={item} />
        ))}
      </div>
    );
  }

  if (videos.length === 0) {
    return (
      <div className={styles["grid"]}>
        <FeedState title={emptyTitle} description={emptyDescription} />
      </div>
    );
  }

  return (
    <div>
      <div className={styles["grid"]}>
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
        <div className={styles["footer"]}>
          <button
            type="button"
            className={styles["loadMore"]}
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
