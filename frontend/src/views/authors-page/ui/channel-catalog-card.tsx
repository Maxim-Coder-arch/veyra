import { ImageIcon } from "lucide-react";

import type { CatalogChannel } from "@/entities/channel";
import { CardImage } from "@/entities/video";
import { getInitials } from "@/shared/lib/user-initials";
import { ChannelLink } from "@/shared/ui/channel-link";
import { Skeleton } from "@/shared/ui/skeleton";

import styles from "./channel-catalog-card.module.scss";
import { PublicationPreview } from "./publication-preview";

const formatSubscribers = new Intl.NumberFormat("ru");

export function ChannelCatalogCard({ channel }: { channel: CatalogChannel }) {
  return (
    <article aria-labelledby={`channel-${channel.id}`} className={styles.card}>
      <ChannelLink channelId={channel.id} className={styles.identity}>
        <div className={styles.banner}>
          <ImageIcon aria-hidden="true" className={styles.mediaFallback} />
          <CardImage src={channel.bannerUrl} />
        </div>
        <div aria-hidden="true" className={styles.avatar}>
          <span>{getInitials(channel.name, channel.slug)}</span>
          <CardImage src={channel.avatarUrl} />
        </div>
        <div className={styles.details}>
          <h2 id={`channel-${channel.id}`}>{channel.name}</h2>
          {channel.slug && <span className={styles.handle}>@{channel.slug}</span>}
          <span>Подписчики: {formatSubscribers.format(channel.subscribersCount)}</span>
          {channel.description?.trim() && <p>{channel.description}</p>}
        </div>
      </ChannelLink>
      {channel.publications.length > 0
        ? <ul aria-label="Последние публикации" className={styles.publications}>
          {channel.publications.map((video) => (
            <li key={video.videoId}><PublicationPreview video={video} /></li>
          ))}
        </ul>
        : <p className={styles.noPublications}>У канала пока нет публикаций</p>}
    </article>
  );
}

export function ChannelCatalogCardSkeleton() {
  return (
    <div aria-hidden="true" className={styles.card}>
      <div className={styles.identity}>
        <Skeleton className={styles.banner} />
        <Skeleton className={styles.avatar} />
        <div className={styles.details}>
          <Skeleton className={styles.skeletonTitle} />
          <Skeleton className={styles.skeletonLine} />
          <Skeleton className={styles.skeletonLine} />
        </div>
      </div>
      <div className={styles.publications}>
        {[0, 1, 2, 3].map((index) => <Skeleton className={styles.preview} key={index} />)}
      </div>
    </div>
  );
}
