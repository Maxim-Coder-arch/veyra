"use client";

import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";

import { ApiError } from "@/shared/api/http";
import { trendingSections, type TrendingType } from "@/shared/config/navigation/trending";

import { trendingRankOptions } from "../../api/overview";
import styles from "../styles/trending-page.module.scss";
import { TrendingHeader, useTrendingPeriod } from "./trending-header";
import { TrendingItems, TrendingItemsSkeleton } from "./trending-items";

export function TrendingRankPage({ type }: { type: TrendingType }) {
  const { period, setPeriod } = useTrendingPeriod(type);
  const options = trendingRankOptions(type, period);
  const ranking = useInfiniteQuery(options);
  const client = useQueryClient();
  const items = ranking.data?.pages.flatMap((page) => page.items) ?? [];
  const warmingUp = ranking.data?.pages[0]?.status === "warming_up";
  const expired = ranking.error instanceof ApiError && ranking.error.status === 410;

  function retry() {
    if (expired) void client.resetQueries({ queryKey: options.queryKey, exact: true });
    else if (ranking.isFetchNextPageError) void ranking.fetchNextPage({ cancelRefetch: false });
    else void ranking.refetch();
  }

  return (
    <div className={styles.container}>
      <div className={styles.page}>
        <TrendingHeader title={trendingSections[type].title} period={period} setPeriod={setPeriod} />
        <div aria-live="polite" className={styles.srOnly} role="status">
          {ranking.isFetching ? "Загружаем подборку." : ""}
        </div>
        <section aria-busy={ranking.isFetching} aria-label="Рейтинг" className={styles.lane}>
          {ranking.isPending && <TrendingItemsSkeleton type={type} />}
          {items.length > 0 && <TrendingItems type={type} items={items} />}
          {!ranking.isPending && !ranking.isError && items.length === 0 && (
            <p className={styles.empty}>
              {warmingUp ? "Данные для этого периода ещё собираются." : "За этот период подборка пока пуста."}
            </p>
          )}
          {ranking.isError ? (
            <div className={styles.error}>
              <p role="alert">{expired ? "Рейтинг обновился. Загрузите актуальную подборку." :
                ranking.isFetchNextPageError ? "Не удалось загрузить продолжение." : "Не удалось загрузить подборку."}</p>
              <button onClick={retry} type="button">{expired ? "Обновить рейтинг" : "Повторить"}</button>
            </div>
          ) : ranking.hasNextPage && (
            <div className={styles.more}>
              <button disabled={ranking.isFetching} onClick={() => void ranking.fetchNextPage({ cancelRefetch: false })} type="button">
                {ranking.isFetchingNextPage ? "Загружаем…" : "Показать ещё"}
              </button>
            </div>
          )}
        </section>
      </div>
    </div>
  );
}
