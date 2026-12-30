"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useMemo } from "react";
import { useSearchParams } from "next/navigation";
import { Search, SearchX } from "lucide-react";

import { resultOptions, readParameters, sorts, type SearchSort, useChangeResults } from "@/features/search";
import { useCurrentUser } from "@/shared/model/auth";
import { groupPages } from "../../model/groups";
import { ResultGroup } from "./result-group";
import { SearchPageSkeleton } from "./search-page-skeleton";
import styles from "../styles/search-page.module.scss";

interface SearchProps {
  query: string;
}

const count = new Intl.NumberFormat("ru");

export function SearchPage(props: SearchProps) {
  const auth = useCurrentUser();
  if (!props.query.trim()) {
    return (
      <section className={styles.state}>
        <Search aria-hidden="true" />
        <h1 className={styles.title}>Поиск</h1>
        <p>Введите запрос, чтобы найти видео, Shorts, категории и каналы.</p>
      </section>
    );
  }
  if (auth.isPending) return <SearchPageSkeleton />;
  const viewer = auth.data?.id ?? "guest";
  return <Results key={viewer} {...props} viewer={viewer} />;
}

function Results({ query, viewer }: SearchProps & { viewer: string }) {
  const route = useSearchParams();
  const changeResults = useChangeResults(viewer);
  const filters = useMemo(() => readParameters(new URLSearchParams(route)), [route]);
  const results = useInfiniteQuery(resultOptions(viewer, query, filters));
  const groups = useMemo(() => groupPages(results.data?.pages ?? [], filters.types), [results.data, filters]);
  if (results.isPending) return <SearchPageSkeleton types={filters.types} />;

  const data = results.data?.pages[0];
  const term = query.trim();
  const catalogTerm = data && data.channels.items.length > 1 && term.length <= 100 ? term : undefined;

  return (
    <section className={styles.page} aria-busy={results.isFetching}>
      <header className={styles.heading}>
        <div>
          <h1 className={styles.title}>Поиск: {term}</h1>
          {data && <p>Найдено: {count.format(data.total)}</p>}
        </div>
        <select aria-label="Сортировка" className={styles.action} value={filters.sort}
          onChange={event => changeResults(query, { ...filters, sort: event.target.value as SearchSort })}>
          {Object.entries(sorts).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
        </select>
      </header>
      {results.isError && !results.isFetchNextPageError && (
        <div role="alert" className={styles.empty}>
          <span>{data ? "Не удалось обновить выдачу." : "Не удалось загрузить результаты поиска."}</span>
          <button type="button" className={styles.action} disabled={results.isFetching}
            onClick={() => void results.refetch()}>Повторить</button>
        </div>
      )}
      {data && (groups.length ? (
        <div className={styles.groups}>
          {groups.map((group, index) => (
            <ResultGroup key={group.kind + index} group={group} catalogTerm={catalogTerm}
              viewerId={viewer === "guest" ? null : viewer} />
          ))}
        </div>
      ) : (
        <div className={styles.state}>
          <SearchX aria-hidden="true" />
          <h2>Ничего не найдено</h2>
          <p>Проверьте написание или попробуйте другой запрос.</p>
        </div>
      ))}
    </section>
  );
}
