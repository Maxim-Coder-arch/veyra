import Link from "next/link";
import type { CSSProperties } from "react";

import { formatDuration } from "@/shared/helper/formatDuration";
import { formatPublishedAt } from "@/shared/helper/formatPublishedAt";
import { formatViews } from "@/shared/helper/formatViews";
import { getCoverPalette } from "@/shared/helper/getCoverPalette";
import { Avatar } from "@/shared/ui/avatar/Avatar";

import type { Video } from "../model/types";
import styles from "./VideoCard.module.css";

type VideoCardProps = {
  video: Video;
};

export function VideoCard({ video }: VideoCardProps) {
  const videoHref = `/video/${video.id}`;
  const channelHref = `/channel/${video.author.id}`;
  const [from, to] = getCoverPalette(video.id);
  const coverStyle = {
    "--cover-from": from,
    "--cover-to": to,
  } as CSSProperties;

  return (
    <article className={styles["card"]}>
      <Link
        href={videoHref}
        className={styles["coverLink"]}
        aria-label={`Смотреть видео «${video.title}»`}
      >
        <div className={styles["cover"]} style={coverStyle}>
          {video.thumbnailUrl ? (
            <img
              className={styles["coverImage"]}
              src={video.thumbnailUrl}
              alt=""
            />
          ) : (
            <span className={styles["coverCategory"]}>{video.category}</span>
          )}
          <span className={styles["duration"]}>
            {formatDuration(video.duration)}
          </span>
        </div>
      </Link>

      <div className={styles["body"]}>
        <Link
          href={channelHref}
          className={styles["avatarLink"]}
          aria-label={`Канал автора ${video.author.name}`}
        >
          <Avatar
            name={video.author.name}
            src={video.author.avatarUrl}
            size="md"
          />
        </Link>

        <div className={styles["info"]}>
          <Link href={videoHref} className={styles["title"]}>
            {video.title}
          </Link>
          <Link href={channelHref} className={styles["author"]}>
            {video.author.name}
          </Link>
          <p className={styles["meta"]}>
            <span>{formatViews(video.views)}</span>
            <span aria-hidden="true">·</span>
            <time dateTime={video.publishedAt}>
              {formatPublishedAt(video.publishedAt)}
            </time>
          </p>
        </div>

        <details className={styles["menu"]}>
          <summary className={styles["menuButton"]}>Ещё</summary>
          <div className={styles["menuPanel"]}>
            <Link href={videoHref}>Открыть видео</Link>
            <Link href={channelHref}>Перейти на канал</Link>
          </div>
        </details>
      </div>
    </article>
  );
}
