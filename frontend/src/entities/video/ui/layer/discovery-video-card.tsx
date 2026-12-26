import { Film, UserRound } from "lucide-react";

import { ChannelLink } from "@/shared/ui/channel-link";

import { CardImage, DiscoveryCardFrame, DiscoveryPlaybackLink, type DiscoveryCardProps } from "./discovery-card-frame";
import styles from "../styles/discovery-card.module.scss";

const formatViews = new Intl.NumberFormat("ru", { notation: "compact" });
const formatDate = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });

function formatDuration(seconds: number) {
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor(seconds / 60) % 60;
  const remainder = String(seconds % 60).padStart(2, "0");
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, "0")}:${remainder}` : `${minutes}:${remainder}`;
}

export function DiscoveryVideoCard({ featuredDescription, ...props }: DiscoveryCardProps & {
  featuredDescription?: string;
}) {
  const { video, onActivate, preview } = props;
  const href = `/video/${encodeURIComponent(video.videoId)}`;
  const channelName = video.channelName.trim();

  return (
    <DiscoveryCardFrame {...props} className={featuredDescription === undefined ? undefined : styles.featuredCard}>
      <DiscoveryPlaybackLink href={href} label={video.title} onActivate={onActivate} tabIndex={-1}>
        <div className={styles.thumbnail} onPointerEnter={preview?.onPointerEnter} onPointerLeave={preview?.onPointerLeave}>
          <Film aria-hidden="true" />
          <CardImage src={video.thumbnailUrl} />
          {preview?.content}
          {video.durationSeconds != null && video.durationSeconds > 0 && (
            <span className={styles.duration}>{formatDuration(video.durationSeconds)}</span>
          )}
        </div>
      </DiscoveryPlaybackLink>
      <div className={styles.details}>
        <ChannelLink channelId={video.channelId} className={styles.avatar} label={channelName || "Открыть канал"}>
          <UserRound aria-hidden="true" />
          <CardImage src={video.channelAvatarUrl} />
        </ChannelLink>
        <div className={styles.copy}>
          <h3 className={styles.title}><DiscoveryPlaybackLink href={href} onActivate={onActivate}>{video.title}</DiscoveryPlaybackLink></h3>
          {channelName && <p className={styles.author}><ChannelLink channelId={video.channelId}>{channelName}</ChannelLink></p>}
          <p className={styles.stats}>
            <span>Просмотры: {formatViews.format(video.viewsCount)}</span>
            {video.publishedAt && <>
              <span aria-hidden="true"> · </span>
              <time dateTime={video.publishedAt}>{formatDate.format(new Date(video.publishedAt))}</time>
            </>}
          </p>
          {featuredDescription && <p className={styles.featuredDescription}>{featuredDescription}</p>}
        </div>
      </div>
    </DiscoveryCardFrame>
  );
}
