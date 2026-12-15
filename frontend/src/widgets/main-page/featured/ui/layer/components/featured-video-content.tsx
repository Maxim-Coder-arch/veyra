import { Play } from "lucide-react";

import { VideoLink } from "@/entities/video";

import type { FeaturedVideoContentProps } from "../../../model/types";

import styles from "../../styles/featured-video.module.scss";

export const FeaturedVideoContent = ({ video }: FeaturedVideoContentProps) => (
  <div className={styles.content}>
    <p className={styles.kicker}>В центре внимания</p>

    <div
      aria-live="polite"
      aria-atomic="true"
      className={styles.copy}
      key={video.id}
    >
      <h1 className={styles.title}>{video.title}</h1>
      <p className={styles.description}>{video.description}</p>
    </div>

    <VideoLink className={styles.watch}href={`/video/${video.id}`}>
      <Play aria-hidden="true" />
      Смотреть
    </VideoLink>
  </div>
);