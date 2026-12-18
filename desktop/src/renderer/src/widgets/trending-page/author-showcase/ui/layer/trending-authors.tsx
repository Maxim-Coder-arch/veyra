import type { TrendingAuthorsProps } from "../../model/types";

import { TrendingAuthorCard } from "./components/trending-author-card";

import styles from "../styles/trending-authors.module.scss";

export function TrendingAuthors({ creators }: TrendingAuthorsProps) {
  return (
    <section
      aria-labelledby="trending-authors-title"
      className={styles.section}
    >
      <header className={styles.heading}>
        <h2 className={styles.title} id="trending-authors-title">
          Авторы в тренде
        </h2>

        <p className={styles.description}>
          Каналы, чьи работы чаще всего попадают в подборки этой недели.
        </p>
      </header>

      <ul className={styles.grid}>
        {creators.map((creator) => (
          <li key={creator.id}>
            <TrendingAuthorCard creator={creator} />
          </li>
        ))}
      </ul>
    </section>
  );
}
