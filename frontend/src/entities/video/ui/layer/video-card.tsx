import Image from "next/image";

import { Play } from "lucide-react";

import { videoCardHover } from "./video-card-hover";
import { VideoLink } from "./video-link";

import { FeedVideo } from "../../model/types";

import styles from "../styles/video-card.module.scss";

export const VideoCard = ({ video, href }: { video: FeedVideo; href?: string }) => {
  const { 
    author,
    duration, 
    image, 
    title, 
    views, 
    vertical
  } = video;

  return (
    <article {...videoCardHover(video.id)}>
      <VideoLink
        aria-label={`${title}, ${author.channel}, ${duration}${views ? `, ${views}` : ""}`}
        className={styles.card}
        data-vertical={vertical || undefined}
        href={href ?? `/video/${video.id}`}
      >
        <span className={styles.thumbnail}>

          <Image alt="" decoding="async" fill sizes="auto" src={image} />

          <span className={styles.duration}>{duration}</span>

          <span className={styles.play} aria-hidden="true"><Play /></span>

        </span>

        <span className={styles.details}>
          <span className={styles.title}>{title}</span>

          <span className={styles.metadata}>{author.channel}{views && ` · ${views}`}</span>
        </span>
      </VideoLink>
    </article>
  );
}
