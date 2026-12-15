import { Search, SlidersHorizontal } from "lucide-react";

import styles from "../../styles/app-header.module.scss";

export const HeaderSearch = () => (
  <form action="/search" className={styles.search} role="search">
    <Search aria-hidden="true" className={styles.searchIcon} />

    <input
      aria-label="Поиск видео"
      name="q"
      placeholder="Что хочешь посмотреть?"
      type="search"
    />

    <button aria-label="Параметры поиска" type="button">
      <SlidersHorizontal aria-hidden="true" />
    </button>
  </form>
);