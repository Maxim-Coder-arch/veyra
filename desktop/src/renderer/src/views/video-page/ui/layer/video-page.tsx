import { Image } from "@/shared/ui/image";
import { Link } from "@/shared/ui/link";

import type { FeedVideo } from "@/entities/video";

import styles from "../styles/video-page.module.scss";

export function VideoPage({ video }: { video: FeedVideo }) {
    return (
        <article className={styles.page}>
            <div className={styles.player}>
                {video.src ? (
                    <video
                        className={styles.video}
                        controls
                        playsInline
                        poster={video.image}
                        src={video.src}
                    />
                ) : (
                    <Image
                        alt={video.title}
                        fill
                        sizes="(min-width: 1024px) 1024px, 100vw"
                        src={video.image}
                    />
                )}
            </div>

            <h1 className={styles.title}>{video.title}</h1>

            <p className={styles.meta}>
                <Link href={`/authors/${video.author.id}`}>{video.author.name}</Link>
                {video.views ? ` · ${video.views}` : ""}
                {video.duration ? ` · ${video.duration}` : ""}
            </p>

            {video.description && (
                <p className={styles.description}>{video.description}</p>
            )}
        </article>
    );
}