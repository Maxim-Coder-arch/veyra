import { ArrowLeft } from "lucide-react";

import { Image } from "@/shared/ui/image";
import { Link } from "@/shared/ui/link";

import type { Creator } from "@/entities/creator";
import { VideoCard, type FeedVideo } from "@/entities/video";
import styles from "../styles/creator-page.module.scss";

export const CreatorPage = ({ creator, videos }: { creator: Creator; videos: readonly FeedVideo[] }) => {
  const regularVideos = videos.filter((video) => !video.vertical);
  const shorts = videos.filter((video) => video.vertical);

  return (
    <div className={styles.page}>
      <Link className={styles.back} href="/#creators">
        <ArrowLeft aria-hidden="true" /> К авторам
      </Link>
      <header className={styles.profile}>
        <Image alt="" className={styles.avatar} height={192} src={creator.avatar} width={192} />
        <div>
          <p className={styles.channel}>{creator.channel}</p>
          <h1>{creator.name}</h1>
          <p>{creator.description}</p>
        </div>
      </header>
      {regularVideos.length > 0 && (
        <section aria-labelledby="author-videos">
          <h2 id="author-videos">Видео</h2>
          <ul className={styles.videos}>
            {regularVideos.map((video) => (
              <li key={video.id}>
                <VideoCard video={video} />
              </li>
            ))}
          </ul>
        </section>
      )}
      {shorts.length > 0 && (
        <section aria-labelledby="author-shorts">
          <h2 id="author-shorts">Shorts</h2>
          <ul className={styles.shorts}>
            {shorts.map((video) => (
              <li key={video.id}>
                <VideoCard video={video} />
              </li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
};
