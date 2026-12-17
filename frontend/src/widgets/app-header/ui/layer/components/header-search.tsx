import Form from "next/form";

import { Search, SlidersHorizontal } from "lucide-react";

import styles from "../../styles/app-header.module.scss";

export const HeaderSearch = () => (
  <Form action="/search" className={styles.search} data-route-search="" role="search">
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
  </Form>
);