import Link from "next/link";

import { Avatar } from "@/shared/ui/avatar/Avatar";
import {
  formatDuration,
  formatPublishedAt,
  formatViews,
} from "@/shared/lib/format";

import styles from "./VideoCard.module.css";

const coverPalettes = [
  ["#2f3f4f", "#1b242c"],
  ["#3b2f4a", "#201a29"],
  ["#4a3b2a", "#241c14"],
  ["#2f4a3e", "#17261f"],
  ["#4a2f36", "#25161a"],
  ["#2f3b4a", "#171e26"],
  ["#403a2c", "#211e16"],
  ["#3a2f2f", "#1f1717"],
];

function getCoverPalette(id) {
  const sum = id
    .split("")
    .reduce((total, symbol) => total + symbol.charCodeAt(0), 0);

  return coverPalettes[sum % coverPalettes.length];
}

export function VideoCard({ video }) {
  const videoHref = `/video/${video.id}`;
  const channelHref = `/channel/${video.author.id}`;
  const [from, to] = getCoverPalette(video.id);
  const coverStyle = {
    "--cover-from": from,
    "--cover-to": to,
  };

  return (
    <article className={styles.card}>
      <Link
        href={videoHref}
        className={styles.coverLink}
        aria-label={`Смотреть видео «${video.title}»`}
      >
        <div className={styles.cover} style={coverStyle}>
          {video.thumbnailUrl ? (
            <img
              className={styles.coverImage}
              src={video.thumbnailUrl}
              alt=""
            />
          ) : (
            <span className={styles.coverCategory}>{video.category}</span>
          )}
          <span className={styles.duration}>
            {formatDuration(video.duration)}
          </span>
        </div>
      </Link>

      <div className={styles.body}>
        <Link
          href={channelHref}
          className={styles.avatarLink}
          aria-label={`Канал автора ${video.author.name}`}
        >
          <Avatar
            name={video.author.name}
            src={video.author.avatarUrl}
            size="md"
          />
        </Link>

        <div className={styles.info}>
          <Link href={videoHref} className={styles.title}>
            {video.title}
          </Link>
          <Link href={channelHref} className={styles.author}>
            {video.author.name}
          </Link>
          <p className={styles.meta}>
            <span>{formatViews(video.views)}</span>
            <span aria-hidden="true">·</span>
            <time dateTime={video.publishedAt}>
              {formatPublishedAt(video.publishedAt)}
            </time>
          </p>
        </div>

        <details className={styles.menu}>
          <summary className={styles.menuButton}>Ещё</summary>
          <div className={styles.menuPanel}>
            <Link href={videoHref}>Открыть видео</Link>
            <Link href={channelHref}>Перейти на канал</Link>
          </div>
        </details>
      </div>
    </article>
  );
}
