"use client";

import { Asterisk, Pause, Play } from "lucide-react";
import { useState } from "react";
import styles from "./feed-marquee.module.scss";

const copies = [0, 1, 2, 3];

export function FeedMarquee() {
  const [paused, setPaused] = useState(false);

  return (
    <div className={styles.marquee}>
      <div aria-hidden="true" className={styles.viewport}>
        <div className={styles.track} data-paused={paused}>
          {[0, 1].map((group) => (
            <div className={styles.group} key={group}>
              {copies.map((copy) => (
                <span className={styles.phrase} key={copy}>Смотри шире <Asterisk /></span>
              ))}
            </div>
          ))}
        </div>
      </div>
      <button
        aria-label={paused ? "Продолжить бегущую строку" : "Остановить бегущую строку"}
        className={styles.pause}
        onClick={() => setPaused(!paused)}
        type="button"
      >
        {paused ? <Play aria-hidden="true" /> : <Pause aria-hidden="true" />}
      </button>
    </div>
  );
}
