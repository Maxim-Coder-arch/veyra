import Link from "next/link";

import { MOCK_VIDEOS } from "@/shared/api/mock-videos";
import { SiteHeader } from "@/widgets/site-header";
import { Sidebar } from "@/widgets/sidebar";
import { VideoFeed } from "@/widgets/video-feed";

import styles from "./SearchPage.module.css";

type SearchPageProps = {
  query: string;
};

export function SearchPage({ query }: SearchPageProps) {
  const cleanQuery = query.trim();
  const normalizedQuery = cleanQuery.toLowerCase();

  const results = normalizedQuery
    ? MOCK_VIDEOS.filter((video) => {
        const fields = [
          video.title,
          video.description ?? "",
          video.category,
          video.author.name,
        ];

        return fields.some((field) =>
          field.toLowerCase().includes(normalizedQuery),
        );
      })
    : [];

  return (
    <div>
      <SiteHeader searchQuery={cleanQuery} />

      <div className={styles["layout"]}>
        <Sidebar activeItem="" />

        <main className={styles["main"]}>
          {cleanQuery ? (
            <>
              <h1 className={styles["title"]}>
                Результаты поиска: «{cleanQuery}»
              </h1>
              <p className={styles["count"]}>Найдено: {results.length}</p>

              <VideoFeed
                videos={results}
                emptyTitle="Ничего не нашли"
                emptyDescription="Попробуйте изменить запрос."
              />
            </>
          ) : (
            <section className={styles["prompt"]}>
              <h1>Поиск</h1>
              <p>Введите запрос в строке поиска.</p>
              <Link href="/" className={styles["backLink"]}>
                На главную
              </Link>
            </section>
          )}
        </main>
      </div>
    </div>
  );
}
