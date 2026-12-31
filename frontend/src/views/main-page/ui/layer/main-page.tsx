"use client";

import { FeedMore } from "@/shared/ui/feed-more";
import { uniqueItems } from "@/shared/lib/pagination";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { Film, Video } from "lucide-react";

import { homeFeedOptions } from "@/entities/video";
import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import { useFeedImpressions } from "@/features/feed-impressions";
import { ApiError } from "@/shared/api/http";
import { HOME_VIDEOS_SECTION_ID } from "@/shared/config/navigation";
import { useCurrentUser } from "@/shared/model/auth";

import { HomeCategoryBar } from "./home-category-bar";
import { MainPageSkeleton, VideoGridSkeleton } from "./main-page-skeleton";
import { HOME_SHORTS_LIMIT } from "./home-shorts-limit";
import styles from "../styles/main-page.module.scss";

export function MainPage({ videosOnly = false }: { videosOnly?: boolean }) {
  const [categoryId, setCategoryId] = useState<string | null>(null);

  function selectCategory(nextCategoryId: string | null) {
    if (nextCategoryId === categoryId) return;
    setCategoryId(nextCategoryId);
    window.scrollTo({ top: 0, behavior: "instant" });
  }

  return (
    <>
      {!videosOnly && <HomeCategoryBar categoryId={categoryId} onSelect={selectCategory} />}
      <HomeFeed categoryId={categoryId} videosOnly={videosOnly} />
    </>
  );
}

function HomeFeed({ categoryId, videosOnly }: { categoryId: string | null; videosOnly: boolean }) {
  const viewer = useCurrentUser();
  const options = homeFeedOptions(viewer.data?.id ?? null, categoryId);
  const queryClient = useQueryClient();
  const feed = useInfiniteQuery({ ...options, enabled: !viewer.isPending });
  const firstPage = feed.data?.pages[0];
  const { observe, recordClick } = useFeedImpressions(firstPage?.feedSessionId);
  const { fetchNextPage, hasNextPage, isFetchNextPageError } = feed;

  useEffect(() => {
    if (categoryId === null && !videosOnly && !viewer.isPending && !feed.isPending && window.location.hash === `#${HOME_VIDEOS_SECTION_ID}`) {
      document.getElementById(HOME_VIDEOS_SECTION_ID)?.scrollIntoView();
    }
  }, [categoryId, feed.isPending, firstPage, viewer.isPending, videosOnly]);

  if (viewer.isPending || feed.isPending) return <MainPageSkeleton videosOnly={videosOnly} />;

  if (!firstPage && feed.isError) {
    return (
      <section className={`${styles.state} ${styles.videoAnchor}`} id={HOME_VIDEOS_SECTION_ID}>
        <h1>Не удалось загрузить ленту</h1>
        <button type="button" onClick={() => void feed.refetch()}>Повторить</button>
      </section>
    );
  }

  const shorts = videosOnly ? [] : uniqueItems([{ items: firstPage?.shorts ?? [] }], item => item.video.videoId).slice(0, HOME_SHORTS_LIMIT);
  const videos = uniqueItems(feed.data?.pages, item => item.video.videoId);
  const videoFeedLabel = viewer.data ? "Для вас" : "Популярное";
  const expired = feed.error instanceof ApiError && feed.error.status === 404;

  if (shorts.length === 0 && videos.length === 0 && !hasNextPage) {
    return (
      <section className={`${styles.state} ${styles.videoAnchor}`} id={HOME_VIDEOS_SECTION_ID}>
        <Film aria-hidden="true" />
        <h1>{categoryId === null ? "В ленте пока нет видео" : "В этой категории пока нет видео"}</h1>
        {categoryId === null && <p>Публичные видео появятся здесь после обработки.</p>}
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
                <ShortWithPreview
                  cardRef={observe(video.videoId, position)}
                  onActivate={() => recordClick(video.videoId, position)}
                  video={video}
                />
              </li>
            ))}
          </ul>
        </section>
      )}

      <section
        aria-label={videosOnly ? videoFeedLabel : undefined}
        aria-labelledby={videosOnly ? undefined : HOME_VIDEOS_SECTION_ID}
      >
        {!videosOnly && (
          <h2 className={`${styles.heading} ${styles.videoAnchor}`} id={HOME_VIDEOS_SECTION_ID}>
            {firstPage?.mode === "Personalized" ? "Для вас" : "Популярные видео"}
          </h2>
        )}
        <ul className={styles.grid}>
          {videos.map(({ video, position }) => (
            <li key={video.videoId}>
              <DiscoveryVideoWithPreview
                cardRef={observe(video.videoId, position)}
                onActivate={() => recordClick(video.videoId, position)}
                video={video}
              />
            </li>
          ))}
          {feed.isFetchingNextPage && <VideoGridSkeleton count={4} />}
        </ul>
        {!videos.length && !hasNextPage && <p className={styles.status}>{categoryId === null ? "В ленте пока нет обычных видео." : "В этой категории пока нет обычных видео."}</p>}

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

        {hasNextPage && !isFetchNextPageError && (
          <div className={styles.state}>
            <FeedMore key={categoryId} className={styles.more} busy={feed.isFetching} fetchNextPage={fetchNextPage} />
          </div>
        )}
      </section>
    </div>
  );
}
