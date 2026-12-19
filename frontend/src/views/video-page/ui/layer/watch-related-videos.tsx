"use client";

import { useInfiniteQuery } from "@tanstack/react-query";

import { DiscoveryVideoCard, DiscoveryVideoCardSkeleton, relatedVideosOptions } from "@/entities/video";

import styles from "../styles/video-page.module.scss";

export function WatchRelatedVideos({ id, viewerId }: { id: string; viewerId: string | null }) {
  const related = useInfiniteQuery(relatedVideosOptions(id, viewerId));
  const videos = Array.from(new Map(
    related.data?.pages.flatMap((page) => page.items)
      .filter((video) => video.videoId !== id)
      .map((video) => [video.videoId, video]),
  ).values());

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
            {videos.map((video) => <DiscoveryVideoCard key={video.videoId} quiet video={video} />)}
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
