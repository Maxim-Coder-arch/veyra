"use client";

import { useInfiniteQuery, useQuery } from "@tanstack/react-query";

import { categoriesOptions } from "@/entities/category";
import { categoryVideosOptions, DiscoveryVideoCardSkeleton } from "@/entities/video";
import { DiscoveryVideoWithPreview } from "@/features/video-playback/preview-card";
import { useFeedImpressions } from "@/features/feed-impressions";
import { useCurrentUser } from "@/shared/model/auth";

import styles from "../styles/search-page.module.scss";

export function CategoryResults({ categoryId }: { categoryId: string }) {
  const auth = useCurrentUser();
  const categories = useQuery(categoriesOptions);
  const feed = useInfiniteQuery({
    ...categoryVideosOptions(categoryId, auth.data?.id ?? null),
    enabled: !auth.isPending,
  });
  const { observe, recordClick } = useFeedImpressions(feed.data?.pages[0]?.feedSessionId);
  const items = feed.data?.pages.flatMap((page) => page.items) ?? [];
  const title = categories.data?.find((category) => category.id === categoryId)?.name
    ?? items[0]?.video.categoryName ?? "Категория";

  return (
    <section aria-busy={feed.isFetching || feed.isPending} className={styles.page}>
      <h1 className={styles.title}>{title}</h1>
      {(feed.isPending || items.length > 0) && (
        <ul className={styles.grid}>
          {feed.isPending && Array.from({ length: 4 }, (_, index) =>
            <li key={index}><DiscoveryVideoCardSkeleton /></li>)}
          {items.map(({ video, position }) => (
            <li key={video.videoId}>
              <DiscoveryVideoWithPreview video={video} cardRef={observe(video.videoId, position)}
                onActivate={() => recordClick(video.videoId, position)} />
            </li>
          ))}
        </ul>
      )}
      {!feed.isPending && !feed.isError && items.length === 0 &&
        <p className={styles.empty}>В этой категории пока нет публичных видео.</p>}
      {feed.isError && <p className={styles.empty} role="alert">Не удалось загрузить видео категории.</p>}
      {(feed.isError || feed.hasNextPage) && (
        <button className={styles.action} disabled={feed.isFetching} type="button" onClick={() => {
          if (feed.isError && !feed.isFetchNextPageError) void feed.refetch();
          else void feed.fetchNextPage({ cancelRefetch: false });
        }}>
          {feed.isError ? "Повторить" : feed.isFetchingNextPage ? "Загрузка…" : "Показать ещё"}
        </button>
      )}
    </section>
  );
}
