import Image from "next/image";
import { Play } from "lucide-react";
import type { FeedVideo } from "../model";
import { VideoLink } from "./video-link";
import styles from "./video-card.module.scss";

export function VideoCard({ video, href }: { video: FeedVideo; href?: string }) {
  const { author, duration, image, title, views, vertical } = video;

  return (
    <article>
      <VideoLink
        aria-label={`${title}, ${author.name}, ${duration}${views ? `, ${views}` : ""}`}
        className={styles.card}
        data-vertical={vertical || undefined}
        href={href}
      >
        <span className={styles.thumbnail}>
          <Image alt="" decoding="async" fill sizes="auto" src={image} />
          <span className={styles.duration}>{duration}</span>
          <span className={styles.play} aria-hidden="true"><Play /></span>
        </span>
        <span className={styles.details}>
          <span className={styles.title}>{title}</span>
          <span className={styles.metadata}>{author.name}{views && ` · ${views}`}</span>
        </span>
      </VideoLink>
    </article>
  );
}
