import Image from "next/image";
import Link from "next/link";
import { ArrowLeft } from "lucide-react";
import type { Creator } from "@/entities/creator";
import { VideoCard, type FeedVideo } from "@/entities/video";
import styles from "../styles/creator-page.module.scss";

export function CreatorPage({ creator, videos }: { creator: Creator; videos: readonly FeedVideo[] }) {
  const regularVideos = videos.filter((video) => !video.vertical);
  const shorts = videos.filter((video) => video.vertical);

  return (
    <div className={styles.page}>
      <Link className={styles.back} href="/authors"><ArrowLeft aria-hidden="true" /> К авторам</Link>
      <header className={styles.profile}>
        <div>
          <p className={styles.channel}>Демонстрационный канал</p>
          <h1>{creator.channel}</h1>
          <div className={styles.owner}>
            <Image alt="" className={styles.avatar} height={48} src={creator.avatar} width={48} />
            <div>
              <p>Автор: {creator.name}</p>
              <p>{creator.description}</p>
            </div>
          </div>
        </div>
      </header>
      {regularVideos.length > 0 && (
        <section aria-labelledby="author-videos">
          <h2 id="author-videos">Видео</h2>
          <ul className={styles.videos}>
            {regularVideos.map((video) => <li key={video.id}><VideoCard video={video} /></li>)}
          </ul>
        </section>
      )}
      {shorts.length > 0 && (
        <section aria-labelledby="author-shorts">
          <h2 id="author-shorts">Shorts</h2>
          <ul className={styles.shorts}>
            {shorts.map((video) => <li key={video.id}><VideoCard video={video} /></li>)}
          </ul>
        </section>
      )}
    </div>
  );
}
