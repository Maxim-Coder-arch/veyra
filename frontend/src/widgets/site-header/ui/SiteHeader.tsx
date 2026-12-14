import Link from "next/link";

import styles from "./SiteHeader.module.css";

type SiteHeaderProps = {
  searchQuery?: string;
};

export function SiteHeader({ searchQuery = "" }: SiteHeaderProps) {
  return (
    <header className={styles["header"]}>
      <div className={styles["inner"]}>
        <Link href="/" className={styles["logo"]} aria-label="veyra — на главную">
          veyra
        </Link>

        <form
          className={styles["search"]}
          action="/search"
          method="get"
          role="search"
        >
          <input
            className={styles["searchInput"]}
            type="search"
            name="q"
            defaultValue={searchQuery}
            placeholder="Поиск"
            aria-label="Поиск видео и каналов на veyra"
          />
          <button type="submit" className={styles["searchButton"]}>
            Найти
          </button>
        </form>

        <div className={styles["actions"]}>
          <button type="button" className={styles["uploadButton"]}>
            Загрузить
          </button>
          <button type="button" className={styles["loginButton"]}>
            Войти
          </button>
        </div>
      </div>
    </header>
  );
}
