"use client";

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
            {videos.map((video) => <DiscoveryVideoWithPreview key={video.videoId} quiet video={video} />)}
          </div>}
          {related.isError ? (
            <div className={styles.actions} role="alert">
              <span>Не удалось загрузить рекомендации.</span>
              <button type="button" onClick={() => {
                if (related.isFetchNextPageError) void related.fetchNextPage({ cancelRefetch: false });
                else void related.refetch();
              }}>Повторить</button>
            </div>
          ) : videos.length === 0 && <p className={styles.muted}>Похожих видео пока нет.</p>}
          {related.hasNextPage && !related.isError && (
            <button className={styles.button} disabled={related.isFetching} type="button"
              onClick={() => void related.fetchNextPage({ cancelRefetch: false })}>
              {related.isFetchingNextPage ? "Загрузка…" : "Ещё похожие видео"}
            </button>
          )}
        </>
      )}
    </section>
  );
}
