"use client";

import { Pause, Play } from "lucide-react";

import { useFeedMarquee } from "../../hooks/use-feed-maquee";

import { MarqueeTrack } from "./components/marquee-track";

import styles from "../styles/feed-marquee.module.scss";

export const FeedMarquee = () => {
  const { paused, toggle } = useFeedMarquee();

  return (
    <div className={styles.marquee}>
      <MarqueeTrack paused={paused} />

      <button
        aria-label={
          paused
            ? "Продолжить бегущую строку"
            : "Остановить бегущую строку"
        }
        className={styles.pause}
        onClick={toggle}
        type="button"
      >
        {paused ? (
          <Play aria-hidden="true" />
        ) : (
          <Pause aria-hidden="true" />
        )}
      </button>
    </div>
  );
};