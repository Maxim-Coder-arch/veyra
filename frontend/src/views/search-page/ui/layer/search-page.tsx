"use client";

import { FeedMore } from "@/shared/ui/feed-more";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { useMemo } from "react";
import { useSearchParams } from "next/navigation";
import { Search, SearchX } from "lucide-react";

import { resultOptions, readParameters, sorts, type SearchSort, useChangeResults } from "@/features/search";
import { useCurrentUser } from "@/shared/model/auth";
import { ApiError } from "@/shared/api/http";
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
  const client = useQueryClient();
  const options = resultOptions(viewer, query, filters);
  const results = useInfiniteQuery(options);
  const expired = results.isFetchNextPageError && results.error instanceof ApiError && results.error.status === 400;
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
      {data && (groups.length || results.hasNextPage ? (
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
      {(groups.length > 0 || results.hasNextPage) && (
        <div className={styles.more} aria-live="polite">
          {results.isFetchNextPageError && (
            <p role="alert">{expired ? "Срок действия поиска истёк." : "Не удалось загрузить ещё результаты."}</p>
          )}
          {results.isFetchNextPageError ? (
            <button type="button" className={styles.action} disabled={results.isFetching}
              onClick={() => expired
                ? void client.resetQueries({ queryKey: options.queryKey, exact: true })
                : void results.fetchNextPage({ cancelRefetch: false })}>
              {expired ? "Начать заново" : "Повторить"}
            </button>
          ) : results.hasNextPage && !results.isError ? (
            <FeedMore key={route.toString()} className={styles.action}
              busy={results.isFetching} fetchNextPage={results.fetchNextPage} />
          ) : !results.isError && <span>Все результаты загружены</span>}
        </div>
      )}
    </section>
  );
}
