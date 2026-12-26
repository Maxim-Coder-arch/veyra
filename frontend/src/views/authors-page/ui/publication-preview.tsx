import { Eye, Film } from "lucide-react";
import Link from "next/link";

import type { ChannelPublication } from "@/entities/channel";
import { CardImage, videoCardHover } from "@/entities/video";

import styles from "./channel-catalog-card.module.scss";

const formatDate = new Intl.DateTimeFormat("ru", { dateStyle: "short", timeZone: "UTC" });
const formatCompactDate = new Intl.DateTimeFormat("ru", {
  day: "2-digit",
  month: "2-digit",
  timeZone: "UTC",
});
const formatViews = new Intl.NumberFormat("ru", { notation: "compact" });

export function PublicationPreview({ video }: { video: ChannelPublication }) {
  const isShort = video.contentType === "Short";
  const publishedAt = new Date(video.publishedAt);
  const date = formatDate.format(publishedAt);
  const href = `/${isShort ? "shorts" : "video"}/${encodeURIComponent(video.videoId)}`;

  return (
    <li {...videoCardHover(video.videoId)}>
      <Link className={styles.preview} href={href} prefetch={false}>
        <Film aria-hidden="true" className={styles.mediaFallback} />
        <CardImage src={video.thumbnailUrl} />
        {isShort && <span className={styles.badge}>Shorts</span>}
        <div className={styles.overlay}>
          <h3>{video.title}</h3>
          <div className={styles.metadata}>
            <time aria-label={date} dateTime={video.publishedAt} title={date}>
              <span className={styles.fullDate}>{date}</span>
              <span className={styles.compactDate}>{formatCompactDate.format(publishedAt)}</span>
            </time>
            <span aria-label={`Просмотры: ${video.viewsCount}`}>
              <Eye aria-hidden="true" /> {formatViews.format(video.viewsCount)}
            </span>
          </div>
        </div>
      </Link>
    </li>
  );
}
