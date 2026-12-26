"use client";

import { useQuery } from "@tanstack/react-query";
import { Clapperboard, Layers3, UsersRound, Zap } from "lucide-react";

import { isTrendingType, trendingPath, trendingSections } from "@/shared/config/navigation/trending";

import { trendingOverviewOptions } from "../../api/overview";
import styles from "../styles/trending-page.module.scss";
import { TrendingHeader, useTrendingPeriod } from "./trending-header";
import { TrendingItems, TrendingItemsSkeleton } from "./trending-items";
import { TrendingLane } from "./trending-section";

const icons = { videos: Clapperboard, shorts: Zap, authors: UsersRound, categories: Layers3 };
const sections = Object.keys(trendingSections).filter(isTrendingType);

export function TrendingPage() {
  const { period, setPeriod } = useTrendingPeriod();
  const overview = useQuery(trendingOverviewOptions(period));
  const data = overview.data;

  return (
    <div className={styles.container}>
      <div className={styles.page}>
        <TrendingHeader title="В тренде" description="То, что быстро набирает интерес прямо сейчас."
          period={period} setPeriod={setPeriod} />
        <div aria-live="polite" className={styles.srOnly} role="status">
          {overview.isFetching ? "Загружаем тренды за выбранный период." : data && !overview.isError ? "Тренды обновлены." : ""}
        </div>
        {overview.isError && <div className={styles.error}>
          <p role="alert">Не удалось {data ? "обновить" : "загрузить"} тренды.</p>
          <button onClick={() => void overview.refetch()} type="button">Повторить</button>
        </div>}
        {(!overview.isError || data) && (
          <div aria-busy={overview.isFetching} className={styles.lanes}>
            {sections.map((type) => (
              <TrendingLane id={`trend-${type}`} title={trendingSections[type].title} icon={icons[type]}
                href={trendingPath(type, period)} key={type} section={data?.[type]}
                loading={overview.isPending} skeleton={<TrendingItemsSkeleton type={type} />}>
                <TrendingItems type={type} items={data?.[type].items ?? []} />
              </TrendingLane>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
