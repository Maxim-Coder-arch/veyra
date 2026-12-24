"use client";

import { Search, SlidersHorizontal, X } from "lucide-react";
import { useState } from "react";

import type { Category } from "@/entities/category";
import type { VideoFilters } from "@/entities/video/studio";
import { workspace } from "@/shared/ui/workspace";

import { contentTypes, sorts, statuses, visibilities } from "./content-location";
import styles from "./studio-content.module.scss";

type FilterChange = Partial<Omit<VideoFilters, "page" | "pageSize">>;

export function ContentFilters({ filters, categories, categoriesUnavailable, change, clear }: {
  filters: VideoFilters;
  categories: readonly Category[];
  categoriesUnavailable: boolean;
  change: (filter: FilterChange) => void;
  clear: () => void;
}) {
  const [search, setSearch] = useState(filters.search ?? "");
  const hasFilters = Boolean(filters.search || filters.status || filters.visibility || filters.categoryId || filters.contentType || filters.sort !== "date_desc");

  function select(key: "visibility" | "status" | "sort" | "categoryId", value: string) {
    if (key === "sort") change({ sort: sorts.find((option) => option.value === value)?.value ?? "date_desc" });
    if (key === "status") change({ status: statuses.find((option) => option.value === value)?.value });
    if (key === "visibility") change({ visibility: visibilities.find((option) => option.value === value)?.value });
    if (key === "categoryId") change({ categoryId: value || undefined });
  }

  return (
    <div className={styles.filters}>
      <div aria-label="Тип материала" className={styles.types} role="group">
        <button aria-pressed={!filters.contentType} onClick={() => change({ contentType: undefined })} type="button">Все материалы</button>
        {contentTypes.map(({ value, label }) => (
          <button aria-pressed={filters.contentType === value} key={value} onClick={() => change({ contentType: value })} type="button">{label}</button>
        ))}
      </div>
      <form className={styles.search} onSubmit={(event) => {
        event.preventDefault();
        change({ search: search.trim() || undefined });
      }} role="search" aria-label="Поиск по контенту канала">
        <label className={styles.searchField}>
          <Search aria-hidden="true" />
          <input aria-label="Искать по названию" maxLength={200} onChange={(event) => setSearch(event.target.value)}
            placeholder="Искать по названию" type="search" value={search} />
        </label>
        <button className={workspace.button} type="submit">Найти</button>
      </form>
      <div className={styles.selects} aria-label="Фильтры и сортировка">
        <label className={workspace.field}>
          <span>Состояние</span>
          <select onChange={(event) => select("status", event.target.value)} value={filters.status ?? ""}>
            <option value="">Любое</option>
            {statuses.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
        <label className={workspace.field}>
          <span>Видимость</span>
          <select onChange={(event) => select("visibility", event.target.value)} value={filters.visibility ?? ""}>
            <option value="">Любая</option>
            {visibilities.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
        <label className={workspace.field}>
          <span>Категория</span>
          <select disabled={categoriesUnavailable} onChange={(event) => select("categoryId", event.target.value)} value={filters.categoryId ?? ""}>
            <option value="">Все категории</option>
            {filters.categoryId && !categories.some(({ id }) => id === filters.categoryId) &&
              <option value={filters.categoryId}>Выбранная категория</option>}
            {categories.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
          </select>
        </label>
        <label className={workspace.field}>
          <span>Сортировка</span>
          <select onChange={(event) => select("sort", event.target.value)} value={filters.sort}>
            {sorts.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
      </div>
      {hasFilters && (
        <button className={styles.clear} onClick={() => { setSearch(""); clear(); }} type="button">
          <SlidersHorizontal aria-hidden="true" /> Сбросить фильтры <X aria-hidden="true" />
        </button>
      )}
    </div>
  );
}
