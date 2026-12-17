import { Search, SlidersHorizontal } from "lucide-react";
import { useNavigate } from "react-router-dom";
import type { FormEvent } from "react";

import styles from "../../styles/app-header.module.scss";

export const HeaderSearch = () => {
  const navigate = useNavigate();

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const formData = new FormData(event.currentTarget);
    const query = formData.get("q");
    const value = typeof query === "string" ? query.trim() : "";

    navigate(value ? `/search?q=${encodeURIComponent(value)}` : "/search");
  }

  return (
    <form
      className={styles.search}
      data-route-search=""
      onSubmit={handleSubmit}
      role="search"
    >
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
};
