"use client";

import { ArrowUpRight, Film, Layers3 } from "lucide-react";
import Link from "next/link";
import { Skeleton } from "@/shared/ui/skeleton";
import { videoCardHover, type VideoCardDto } from "@/entities/video";
import { ChannelLink } from "@/shared/ui/channel-link";
import styles from "./category-card.module.scss";

export interface CategoryPreview {
  id: string;
  name: string;
  videos: VideoCardDto[];
}

export function TrendVideoPreview({ video, compact = false }: { video: VideoCardDto; compact?: boolean }) {
  const path = video.contentType === "Short" ? "shorts" : "video";
  const format = video.contentType === "Short" ? "Shorts" : "Видео";
  const label = compact ? format + ": " + video.title : video.title;
  const href = `/${path}/${encodeURIComponent(video.videoId)}`;
  return (
    <div {...videoCardHover(video.videoId, compact ? styles.compact : styles.preview)}>
      <Link aria-label={label} className={styles.previewImage} href={href} prefetch={false} tabIndex={-1}>
        <Film aria-hidden="true" />
        <TrendImage src={video.thumbnailUrl} />
      </Link>
      <span className={styles.previewCopy}>
        {compact && <span className={styles.muted}>{format}</span>}
        <Link aria-label={label} className={styles.previewTitle} href={href} prefetch={false}>{video.title}</Link>
        {video.channelName && (
          <ChannelLink channelId={video.channelId} className={styles.muted}>{video.channelName}</ChannelLink>
        )}
      </span>
    </div>
  );
}

export function TrendImage({ src }: { src: string | null }) {
  return src && (
    <img alt="" decoding="async" key={src} loading="lazy"
      onError={(event) => { event.currentTarget.hidden = true; }} src={src} />
  );
}

export function TrendingCategoryCard({ category, empty = "В рейтинге категории пока нет обычных видео." }: { category: CategoryPreview; empty?: string }) {
  return (
    <article className={styles.categoryCard}>
      <h3>
        <Link href={{ pathname: "/search", query: { categoryId: category.id } }} prefetch={false}>
          <span className={styles.categoryIcon}><Layers3 aria-hidden="true" /></span>
          <span>{category.name}</span>
          <ArrowUpRight aria-hidden="true" />
        </Link>
      </h3>
      {category.videos.length > 0 ? (
        <div className={styles.categoryVideos}>
          {category.videos.map((video) => <TrendVideoPreview key={video.videoId} video={video} />)}
        </div>
      ) : <p className={styles.muted}>{empty}</p>}
    </article>
  );
}

export function CategoryCardSkeleton() {
  return (
    <div className={styles.categoryCard} aria-hidden="true">
      <Skeleton className={styles.headingPlaceholder} />
      <div className={styles.categoryVideos}>
        {[0, 1, 2, 3].map(index => (
          <div className={styles.preview} key={index}>
            <Skeleton className={styles.previewImage} />
            <Skeleton className={styles.line} />
            <Skeleton className={styles.line} />
          </div>
        ))}
      </div>
    </div>
  );
}
