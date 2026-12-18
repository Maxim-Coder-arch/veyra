import { Play } from "lucide-react";

import { Image } from "@/shared/ui/image";

import { VideoLink, type TrendingVideo } from "@/entities/video";

import styles from "../../styles/trending-video-card.module.scss";

export const TrendingVideoCard = ({ video }: { video: TrendingVideo }) => {
  const { author, duration, image, title, views } = video;

  return (
    <article>
      <VideoLink
        aria-label={`${title}, ${author.name}, ${duration}${views ? `, ${views}` : ""}`}
        className={styles.card}
        href={`/video/${video.id}`}
      >
        <span className={styles.thumbnail}>
          <Image alt="" decoding="async" fill sizes="auto" src={image} />

          <span className={styles.duration}>{duration}</span>

          <span aria-hidden="true" className={styles.play}>
            <Play />
          </span>
        </span>

        <span className={styles.body}>
          <span className={styles.title}>{title}</span>

          <span className={styles.author}>
            <Image
              alt=""
              className={styles.avatar}
              height={32}
              src={author.avatar}
              width={32}
            />

            <span className={styles.authorText}>
              <span className={styles.authorName}>{author.name}</span>

              {views && <span className={styles.views}>{views}</span>}
            </span>
          </span>
        </span>
      </VideoLink>
    </article>
  );
};
