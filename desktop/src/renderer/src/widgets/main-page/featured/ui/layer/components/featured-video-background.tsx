import { Image } from "@/shared/ui/image";

import type { FeaturedVideoBackgroundProps } from "../../../model/types";

import styles from "../../styles/featured-video.module.scss";

export const FeaturedVideoBackground = ({
  videos,
  selectedIndex,
}: FeaturedVideoBackgroundProps) => (
  <div className={styles.images} aria-hidden="true">
    {videos.map(({ id, image }, index) => (
      <div
        className={styles.imageLayer}
        data-visible={index === selectedIndex}
        key={id}
      >
        <Image
          alt=""
          fill
          preload={index === 0}
          sizes="100vw"
          src={image}
        />
      </div>
    ))}
  </div>
);