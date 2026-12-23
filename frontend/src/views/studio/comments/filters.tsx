"use client";

import { Search, X } from "lucide-react";

import { MAX_COMMENT_SEARCH, type CommentsLocation } from "./location";
import styles from "./comments.module.scss";

export function CommentFilters({ location, onChange }: {
  location: CommentsLocation;
  onChange: (changes: Partial<CommentsLocation>) => void;
}) {
  return (
    <div className={styles.filters}>
      <form className={styles.search} onSubmit={(event) => {
        event.preventDefault();
        const value = new FormData(event.currentTarget).get("search");
        if (typeof value === "string") onChange({ search: value.trim() });
      }}>
        <label htmlFor="studio-comment-search">Поиск комментариев</label>
        <div className={styles.searchControl}>
          <input defaultValue={location.search} id="studio-comment-search" key={location.search} maxLength={MAX_COMMENT_SEARCH}
            name="search" placeholder="Текст, автор или публикация" type="search" />
          <button type="submit"><Search aria-hidden="true" /> Найти</button>
          {location.search && <button aria-label="Очистить поиск" type="button" onClick={() => onChange({ search: "" })}><X aria-hidden="true" /></button>}
        </div>
      </form>
      <div className={styles.selects}>
        <label>Формат
          <select aria-label="Формат" value={location.contentType ?? ""} onChange={(event) => {
            const value = event.target.value;
            onChange({ contentType: value === "Video" || value === "Short" ? value : undefined });
          }}>
            <option value="">Все публикации</option>
            <option value="Video">Видео</option>
            <option value="Short">Shorts</option>
          </select>
        </label>
        <label>Состояние
          <select aria-label="Состояние" value={location.status} onChange={(event) => onChange({ status: event.target.value === "deleted" ? "deleted" : "published" })}>
            <option value="published">Опубликованные</option>
            <option value="deleted">Удалённые</option>
          </select>
        </label>
        <label>Ответ автора
          <select aria-label="Ответ автора" value={location.reply} onChange={(event) => {
            const value = event.target.value;
            onChange({ reply: value === "answered" || value === "unanswered" ? value : "all" });
          }}>
            <option value="all">Все комментарии</option>
            <option value="unanswered">Без ответа автора</option>
            <option value="answered">С ответом автора</option>
          </select>
        </label>
        <label>Сортировка
          <select aria-label="Сортировка" value={location.sort} onChange={(event) => onChange({ sort: event.target.value === "old" ? "old" : "new" })}>
            <option value="new">Сначала новые</option>
            <option value="old">Сначала старые</option>
          </select>
        </label>
      </div>
    </div>
  );
}
