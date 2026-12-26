import { ArrowUpRight, Film, Layers3, UserRound } from "lucide-react";
import Link from "next/link";

import { videoCardHover, type VideoCardDto } from "@/entities/video";
import { ChannelLink } from "@/shared/ui/channel-link";

import type { TrendingCategory, TrendingChannel } from "../../model/overview";
import styles from "../styles/trending-page.module.scss";

const count = new Intl.NumberFormat("ru");
const delta = new Intl.NumberFormat("ru", { signDisplay: "exceptZero" });

export function TrendVideoPreview({ video }: { video: VideoCardDto }) {
  const path = video.contentType === "Short" ? "shorts" : "video";
  const href = `/${path}/${encodeURIComponent(video.videoId)}`;
  return (
    <div {...videoCardHover(video.videoId, styles.preview)}>
      <Link aria-label={video.title} className={styles.previewImage} href={href} prefetch={false} tabIndex={-1}>
        <Film aria-hidden="true" />
        <TrendImage src={video.thumbnailUrl} />
      </Link>
      <span className={styles.previewCopy}>
        <Link className={styles.previewTitle} href={href} prefetch={false}>{video.title}</Link>
        {video.channelName && (
          <ChannelLink channelId={video.channelId} className={styles.muted}>{video.channelName}</ChannelLink>
        )}
      </span>
    </div>
  );
}

function TrendImage({ src }: { src: string | null }) {
  return src && (
    <img alt="" decoding="async" key={src} loading="lazy"
      onError={(event) => { event.currentTarget.hidden = true; }} src={src} />
  );
}

export function TrendingAuthorCard({ channel, netSubscribers }: {
  channel: TrendingChannel;
  netSubscribers: number | null;
}) {
  return (
    <article className={styles.authorCard}>
      <ChannelLink channelId={channel.id} className={styles.authorProfile} label={channel.name}>
        <div className={styles.authorBanner} aria-hidden="true"><TrendImage src={channel.bannerUrl} /></div>
        <div className={styles.authorIdentity}>
          <div className={styles.authorAvatar} aria-hidden="true">
            <UserRound /><TrendImage src={channel.avatarUrl} />
          </div>
          <div className={styles.authorCopy}>
            <h3>{channel.name}</h3>
            {channel.slug && <span className={styles.muted}>@{channel.slug}</span>}
          </div>
          <ArrowUpRight aria-hidden="true" />
        </div>
      </ChannelLink>
      <div className={styles.authorStats}>
        <span className={styles.authorCount}>{count.format(channel.subscribersCount)}</span>
        <span className={styles.muted}>Подписчики</span>
        {netSubscribers !== null && <span className={styles.change} data-positive={netSubscribers > 0}>
          {delta.format(netSubscribers)} за период
        </span>}
      </div>
      <div className={styles.authorLatest}>
        {channel.latestVideo
          ? <><span className={styles.muted}>Последняя публикация</span>
            <TrendVideoPreview video={channel.latestVideo} /></>
          : <span className={styles.muted}>Публичных публикаций нет</span>}
      </div>
    </article>
  );
}

export function TrendingCategoryCard({ category }: { category: TrendingCategory }) {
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
      ) : <p className={styles.muted}>В рейтинге категории пока нет обычных видео.</p>}
    </article>
  );
}

export function TrendingViewChange({ views, previousViews }: { views: number; previousViews: number }) {
  return (
    <p className={styles.videoChange}>
      <strong className={styles.change} data-positive={views > previousViews}>
        {delta.format(views - previousViews)}
      </strong>
      {" "}квалиф. просмотров к прошлому периоду
    </p>
  );
}
