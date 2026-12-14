"use client";

import { useFeaturedVideo } from "../../hooks/use-featured-video";

import { FeaturedVideoProps } from "../../model/types";

import { FeaturedVideoBackground } from "./components/featured-video-background";
import { FeaturedVideoContent } from "./components/featured-video-content";
import { FeaturedVideoControls } from "./components/featured-video-controls";

import styles from "../styles/featured-video.module.scss";

export const FeaturedVideo = ({ videos }: FeaturedVideoProps) => {
  const { video, selectedIndex, move, select } = useFeaturedVideo(videos);

  if (!video) return null;

  return (
    <section
      className={styles.hero}
      id="home"
      aria-label="Рекомендованные видео"
      aria-roledescription="карусель"
    >
      <FeaturedVideoBackground
        videos={videos}
        selectedIndex={selectedIndex}
      />

      <FeaturedVideoContent video={video} />

      <FeaturedVideoControls
        videos={videos}
        selectedIndex={selectedIndex}
        onMove={move}
        onSelect={select}
      />
    </section>
  );
};