"use client";

import { FeedMore } from "@/shared/ui/feed-more";
import { DiscoveryVideoCardSkeleton, type VideoCardDto } from "@/entities/video";
import { DiscoveryVideoWithPreview } from "@/features/video-playback/preview-card";

import styles from "../styles/video-page.module.scss";

export function WatchRelatedVideos({ videos, related }: {
  videos: VideoCardDto[];
  related: {
    isPending: boolean;
    isError: boolean;
    isFetching: boolean;
    isFetchingNextPage: boolean;
    isFetchNextPageError: boolean;
    hasNextPage: boolean;
    fetchNextPage: (options: { cancelRefetch: boolean }) => Promise<unknown>;
    refetch: () => Promise<unknown>;
  };
}) {

  return (
    <section aria-labelledby="watch-related" className={styles.related}>
      <h2 id="watch-related">Похожие видео</h2>
      {related.isPending ? (
        <div aria-label="Загрузка рекомендаций" className={styles.relatedGrid} role="status">
          <DiscoveryVideoCardSkeleton /><DiscoveryVideoCardSkeleton />
        </div>
      ) : (
        <>
          {videos.length > 0 && <div className={styles.relatedGrid}>
            {videos.map((video) => <DiscoveryVideoWithPreview key={video.videoId} video={video} />)}
          </div>}
          {related.isError ? (
            <div className={styles.actions} role="alert">
              <span>Не удалось загрузить рекомендации.</span>
              <button type="button" disabled={related.isFetching} onClick={() => {
                if (related.isFetchNextPageError) void related.fetchNextPage({ cancelRefetch: false });
                else void related.refetch();
              }}>Повторить</button>
            </div>
          ) : videos.length === 0 && <p className={styles.muted}>Похожих видео пока нет.</p>}
          {related.hasNextPage && !related.isError && (
            <FeedMore className={styles.button} busy={related.isFetching}
              fetchNextPage={related.fetchNextPage} label="Ещё похожие видео" />
          )}
        </>
      )}
    </section>
  );
}
