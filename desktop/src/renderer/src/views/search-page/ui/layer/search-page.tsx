import { Link } from "@/shared/ui/link";

import { VideoCard, type FeedVideo } from "@/entities/video";

import styles from "../styles/search-page.module.scss";

export function SearchPage({
    query,
    videos,
}: {
    query: string;
    videos: readonly FeedVideo[];
}) {
    return (
        <section className={styles.page}>
            <h1 className={styles.title}>
                {query ? `Поиск: ${query}` : "Поиск"}
            </h1>

            {videos.length > 0 ? (
                <ul className={styles.grid}>
                    {videos.map((video) => (
                        <li key={video.id}>
                            <VideoCard video={video} />
                        </li>
                    ))}
                </ul>
            ) : (
                <p className={styles.empty}>
                    {query
                        ? "По этому запросу ничего не найдено. Попробуйте другой запрос."
                        : "Введите запрос в строку поиска."}
                    <Link className={styles.link} href="/">
                        На главную
                    </Link>
                </p>
            )}
        </section>
    );
}