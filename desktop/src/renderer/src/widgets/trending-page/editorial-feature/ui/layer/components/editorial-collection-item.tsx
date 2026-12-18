import { ArrowUpRight } from "lucide-react";

import { Image } from "@/shared/ui/image";

import { VideoLink, type TrendingVideo } from "@/entities/video";

import styles from "../../styles/editorial-collection-item.module.scss";

export const EditorialCollectionItem = ({ video }: { video: TrendingVideo }) => (
  <VideoLink
    aria-label={`${video.title}, ${video.author.name}, ${video.duration}`}
    className={styles.item}
    href={`/video/${video.id}`}
  >
    <span className={styles.thumbnail}>
      <Image alt="" fill sizes="auto" src={video.image} />
    </span>

    <span className={styles.body}>
      <span className={styles.title}>{video.title}</span>

      <span className={styles.meta}>
        {video.author.name} · {video.duration}
      </span>
    </span>

    <ArrowUpRight aria-hidden="true" className={styles.arrow} />
  </VideoLink>
);
