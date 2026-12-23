import { useInfiniteQuery } from "@tanstack/react-query";
import { ArrowRight } from "lucide-react";
import Link from "next/link";

import { channelVideosOptions, DiscoveryVideoCardSkeleton, ShortCardSkeleton, type VideoContentType, type VideoFeedItem } from "@/entities/video";
import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import { useFeedImpressions } from "@/features/feed-impressions";
import { channelPath } from "@/shared/config/navigation";

import styles from "./channel-page.module.scss";

const previewCount = 6;

export function ChannelVideos({ channelId, viewerId, contentType, preview = false }: {
  channelId: string;
  viewerId: string | null;
  contentType: VideoContentType;
  preview?: boolean;
}) {
  const feed = useInfiniteQuery(channelVideosOptions(channelId, viewerId, contentType));
  const { observe, recordClick } = useFeedImpressions(feed.data?.pages[0]?.feedSessionId);
  const isShort = contentType === "Short";
  const label = isShort ? "Shorts" : preview ? "Последние видео" : "Видео";
  const CardSkeleton = isShort ? ShortCardSkeleton : DiscoveryVideoCardSkeleton;
  const entries = feed.data?.pages.flatMap((page) => page.items) ?? [];
  const visible = preview ? entries.slice(0, previewCount) : entries;
  const featured = preview && !isShort ? visible[0] : undefined;
  const remaining = featured ? visible.slice(1) : visible;
  const isEmpty = !feed.isPending && !feed.isError && entries.length === 0;
  const gridClass = isShort ? styles.shorts : styles.videos;
  const sectionPath = channelPath(channelId) + (isShort ? "/shorts" : "/videos");

  function renderCard(item: VideoFeedItem, feature = false) {
    const { video, position } = item;
    const props = {
      video,
      cardRef: observe(video.videoId, position),
      onActivate: () => recordClick(video.videoId, position),
    };

    return isShort
      ? <ShortWithPreview {...props} flatCaption quiet />
      : <DiscoveryVideoWithPreview {...props} featuredDescription={feature ? video.description.trim() : undefined} quiet />;
  }

  if (preview && isEmpty) return null;

  return (
    <section aria-label={label} aria-busy={feed.isPending || feed.isFetchingNextPage} className={styles.publications}>
      {featured && (
        <div className={styles.featured}>
          <h2>Новое на канале</h2>
          {renderCard(featured, true)}
        </div>
      )}
      {(!featured || remaining.length > 0) && (
        <div className={styles.sectionHeading}>
          <h2>{label}</h2>
          {preview && entries.length > 0 && (
            <Link className={styles.sectionLink} href={sectionPath} aria-label={isShort ? "Все Shorts" : "Все видео"}>
              Смотреть все <ArrowRight aria-hidden="true" />
            </Link>
          )}
        </div>
      )}
      {(feed.isPending || remaining.length > 0) && (
        <ul className={gridClass}>
          {feed.isPending && Array.from({ length: 4 }, (_, index) => <li key={index}><CardSkeleton /></li>)}
          {remaining.map((item) => <li key={item.video.videoId}>{renderCard(item)}</li>)}
        </ul>
      )}
      {isEmpty && <p className={styles.state}>{isShort ? "На канале пока нет Shorts." : "На канале пока нет видео."}</p>}
      {feed.isError && (
        <div className={styles.state}>
          <p role="alert">{feed.isFetchNextPageError ? "Не удалось загрузить продолжение." : "Не удалось загрузить публикации."}</p>
          <button className={styles.button} disabled={feed.isFetching} type="button" onClick={() => {
            if (feed.isFetchNextPageError) void feed.fetchNextPage({ cancelRefetch: false });
            else void feed.refetch();
          }}>Повторить</button>
        </div>
      )}
      {!preview && feed.hasNextPage && !feed.isError && (
        <button className={styles.button} disabled={feed.isFetching}
          onClick={() => void feed.fetchNextPage({ cancelRefetch: false })} type="button">
          {feed.isFetchingNextPage ? "Загрузка…" : "Показать ещё"}
        </button>
      )}
    </section>
  );
}
