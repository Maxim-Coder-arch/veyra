import { Film, UserRound } from "lucide-react";

import { CardImage, DiscoveryCardFrame, type DiscoveryCardProps } from "./discovery-card-frame";
import styles from "../styles/discovery-card.module.scss";

const formatViews = new Intl.NumberFormat("ru", { notation: "compact" });
const formatDate = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });

function formatDuration(seconds: number) {
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor(seconds / 60) % 60;
  const remainder = String(seconds % 60).padStart(2, "0");
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, "0")}:${remainder}` : `${minutes}:${remainder}`;
}

export function DiscoveryVideoCard(props: DiscoveryCardProps) {
  const { video } = props;

  return (
    <DiscoveryCardFrame {...props}>
      <div className={styles.thumbnail}>
        <Film aria-hidden="true" />
        <CardImage src={video.thumbnailUrl} />
        {video.durationSeconds != null && video.durationSeconds > 0 && (
          <span className={styles.duration}>{formatDuration(video.durationSeconds)}</span>
        )}
      </div>
      <div className={styles.details}>
        <div className={styles.avatar}>
          <UserRound aria-hidden="true" />
          <CardImage src={video.authorAvatarUrl ?? video.channelAvatarUrl} />
        </div>
        <div className={styles.copy}>
          <h3 className={styles.title}>{video.title}</h3>
          <p className={styles.author}>{video.authorName || video.channelName}</p>
          <p className={styles.stats}>
            <span>Просмотры: {formatViews.format(video.viewsCount)}</span>
            {video.publishedAt && <>
              <span aria-hidden="true"> · </span>
              <time dateTime={video.publishedAt}>{formatDate.format(new Date(video.publishedAt))}</time>
            </>}
          </p>
        </div>
      </div>
    </DiscoveryCardFrame>
  );
}
