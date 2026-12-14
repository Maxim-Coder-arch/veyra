"use client";

import Image from "next/image";
import { ArrowLeft, ArrowRight, Play } from "lucide-react";
import { useState } from "react";
import { VideoLink, type FeaturedVideoData } from "@/entities/video";
import styles from "./featured-video.module.scss";

export function FeaturedVideo({ videos }: { videos: readonly FeaturedVideoData[] }) {
  const [selected, setSelected] = useState(0);
  const video = videos[selected];

  function move(direction: number) {
    setSelected((current) => (current + direction + videos.length) % videos.length);
  }

  return (
    <section className={styles.hero} id="home" aria-label="Рекомендованные видео" aria-roledescription="карусель">
      <div className={styles.images} aria-hidden="true">
        {videos.map(({ id, image }, index) => (
          <div className={styles.imageLayer} data-visible={index === selected} key={id}>
            <Image alt="" fill preload={index === 0} sizes="100vw" src={image} />
          </div>
        ))}
      </div>
      <div className={styles.content}>
        <p className={styles.kicker}>В центре внимания</p>
        <div aria-live="polite" aria-atomic="true" className={styles.copy} key={video.id}>
          <h1 className={styles.title}>{video.title}</h1>
          <p className={styles.description}>{video.description}</p>
        </div>
        <VideoLink className={styles.watch}>
          <Play aria-hidden="true" /> Смотреть
        </VideoLink>
      </div>
      <div className={styles.controls} aria-label="Слайды" role="group">
        <button aria-label="Предыдущее видео" className={styles.arrow} onClick={() => move(-1)} type="button">
          <ArrowLeft aria-hidden="true" />
        </button>
        <div className={styles.indicators}>
          {videos.map(({ id, title }, index) => (
            <button
              aria-label={title}
              aria-pressed={selected === index}
              className={styles.indicator}
              key={id}
              onClick={() => setSelected(index)}
              type="button"
            />
          ))}
        </div>
        <button aria-label="Следующее видео" className={styles.arrow} onClick={() => move(1)} type="button">
          <ArrowRight aria-hidden="true" />
        </button>
      </div>
    </section>
  );
}
