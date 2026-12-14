"use client";

import { useMemo, useState } from "react";

import { CategoryFilter } from "@/features/category-filter";
import { MOCK_VIDEOS } from "@/shared/api/mock-videos";
import { VIDEO_CATEGORIES } from "@/entities/video";
import { SiteHeader } from "@/widgets/site-header";
import { Sidebar } from "@/widgets/sidebar";
import { VideoFeed } from "@/widgets/video-feed";

import styles from "./HomePage.module.css";

const FIRST_BATCH = 8;

export function HomePage() {
  const [activeCategory, setActiveCategory] = useState("Все");
  const [visibleCount, setVisibleCount] = useState(FIRST_BATCH);
  const [isLoadingMore, setIsLoadingMore] = useState(false);

  const filteredVideos = useMemo(() => {
    if (activeCategory === "Все") {
      return MOCK_VIDEOS;
    }

    return MOCK_VIDEOS.filter(
      (video) => video.category === activeCategory,
    );
  }, [activeCategory]);

  const visibleVideos = filteredVideos.slice(0, visibleCount);
  const hasMore = visibleCount < filteredVideos.length;

  function handleCategoryChange(category) {
    setActiveCategory(category);
    setVisibleCount(FIRST_BATCH);
  }

  function handleLoadMore() {
    if (isLoadingMore) {
      return;
    }

    setIsLoadingMore(true);

    // Здесь потом будет запрос к бэкенду, а пока просто показываем загрузку.
    window.setTimeout(() => {
      setVisibleCount((count) => count + 4);
      setIsLoadingMore(false);
    }, 600);
  }

  return (
    <div className={styles.page}>
      <SiteHeader />

      <div className={styles.layout}>
        <Sidebar />

        <main className={styles.main}>
          <div className={styles.categories}>
            <CategoryFilter
              categories={VIDEO_CATEGORIES}
              activeCategory={activeCategory}
              onChange={handleCategoryChange}
            />
          </div>

          <VideoFeed
            videos={visibleVideos}
            hasMore={hasMore}
            isLoadingMore={isLoadingMore}
            onLoadMore={handleLoadMore}
            emptyTitle="В этой категории пока тихо"
            emptyDescription="Загляните в другую тему — там уже есть что посмотреть."
          />
        </main>
      </div>
    </div>
  );
}
