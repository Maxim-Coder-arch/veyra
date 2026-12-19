"use client";

import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef } from "react";
import { Film, Video } from "lucide-react";

import { DiscoveryVideoCard, homeFeedOptions, ShortCard } from "@/entities/video";
import { useFeedImpressions } from "@/features/feed-impressions";
import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";

import { MainPageSkeleton, VideoGridSkeleton } from "./main-page-skeleton";
import { HOME_SHORTS_LIMIT } from "./home-shorts-limit";
import styles from "../styles/main-page.module.scss";

export function MainPage() {
  const viewer = useCurrentUser();
  const options = homeFeedOptions(viewer.data?.id ?? null);
  const queryClient = useQueryClient();
  const feed = useInfiniteQuery({ ...options, enabled: !viewer.isPending });
  const firstPage = feed.data?.pages[0];
  const { observe, recordClick } = useFeedImpressions(firstPage?.feedSessionId);
  const sentinel = useRef<HTMLDivElement>(null);
  const { fetchNextPage, hasNextPage, isFetching, isFetchNextPageError } = feed;

  useEffect(() => {
    const target = sentinel.current;
    if (!target || !hasNextPage || isFetching || isFetchNextPageError) return;

    const observer = new IntersectionObserver(([entry]) => {
      if (entry?.isIntersecting) void fetchNextPage({ cancelRefetch: false });
    }, { rootMargin: "360px 0px" });
    observer.observe(target);
    return () => observer.disconnect();
  }, [fetchNextPage, hasNextPage, isFetching, isFetchNextPageError]);

  if (viewer.isPending || feed.isPending) return <MainPageSkeleton />;

  if (!firstPage && feed.isError) {
    return (
      <section className={styles.state}>
        <h1>Не удалось загрузить ленту</h1>
        <button type="button" onClick={() => void feed.refetch()}>Повторить</button>
      </section>
    );
  }

  const shorts = firstPage?.shorts.slice(0, HOME_SHORTS_LIMIT) ?? [];
  const videos = feed.data?.pages.flatMap((page) => page.items) ?? [];
  const expired = feed.error instanceof ApiError && feed.error.status === 404;

  if (shorts.length === 0 && videos.length === 0 && !hasNextPage) {
    return (
      <section className={styles.state}>
        <Film aria-hidden="true" />
        <h1>В ленте пока нет видео</h1>
        <p>Публичные видео появятся здесь после обработки.</p>
      </section>
    );
  }

  return (
    <div className={styles.feed}>
      {shorts.length > 0 && (
        <section aria-labelledby="home-shorts">
          <h2 className={styles.heading} id="home-shorts"><Video aria-hidden="true" /> Shorts</h2>
          <ul className={styles.shorts}>
            {shorts.map(({ video, position }) => (
              <li key={video.videoId}>
                <ShortCard
                  cardRef={observe(video.videoId, position)}
                  onActivate={() => recordClick(video.videoId, position)}
                  video={video}
                />
              </li>
            ))}
          </ul>
        </section>
      )}

      {(videos.length > 0 || hasNextPage) && (
        <section aria-labelledby="home-videos">
          <h2 className={styles.heading} id="home-videos">
            {firstPage?.mode === "Personalized" ? "Для вас" : "Популярные видео"}
          </h2>
          <ul className={styles.grid}>
            {videos.map(({ video, position }) => (
              <li key={video.videoId}>
                <DiscoveryVideoCard
                  cardRef={observe(video.videoId, position)}
                  onActivate={() => recordClick(video.videoId, position)}
                  video={video}
                />
              </li>
            ))}
            {feed.isFetchingNextPage && <VideoGridSkeleton count={4} />}
          </ul>

          {feed.isFetchingNextPage && <p className={styles.status} role="status">Загружаем видео…</p>}

          {isFetchNextPageError && (
            <div className={styles.state}>
              <p role="status">{expired ? "Сессия ленты истекла." : "Не удалось загрузить следующую страницу."}</p>
              <button type="button" onClick={() => {
                if (expired) void queryClient.resetQueries({ queryKey: options.queryKey, exact: true });
                else void fetchNextPage({ cancelRefetch: false });
              }}>
                {expired ? "Обновить ленту" : "Повторить"}
              </button>
            </div>
          )}

          {hasNextPage && <div aria-hidden="true" className={styles.sentinel} ref={sentinel} />}
        </section>
      )}
    </div>
  );
}
