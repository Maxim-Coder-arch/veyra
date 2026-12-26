"use client";

import { useQuery } from "@tanstack/react-query";
import { Clapperboard, Layers3, UsersRound, Zap } from "lucide-react";
import { useState } from "react";

import { DiscoveryVideoCardSkeleton, ShortCardSkeleton } from "@/entities/video";
import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import { Skeleton } from "@/shared/ui/skeleton";

import { trendingOverviewOptions } from "../../api/overview";
import { trendingPeriods, type TrendingPeriod } from "@/shared/config/navigation/trending";
import styles from "../styles/trending-page.module.scss";
import { TrendingAuthorCard, TrendingCategoryCard, TrendingViewChange } from "./trending-cards";
import { TrendingLane } from "./trending-section";

export function TrendingPage() {
  const [period, setPeriod] = useState<TrendingPeriod>("24h");
  const overview = useQuery(trendingOverviewOptions(period));
  const data = overview.data;
  const loading = overview.isPending;

  return (
    <div className={styles.container}>
      <div className={styles.page}>
        <header className={styles.header}>
          <div>
            <h1>В тренде</h1>
            <p>То, что быстро набирает интерес прямо сейчас.</p>
          </div>
          <fieldset className={styles.periods}>
            <legend className={styles.srOnly}>Период трендов</legend>
            {trendingPeriods.map(({ value, label }) => (
              <label key={value}>
                <input checked={period === value} name="trending-period" onChange={() => setPeriod(value)}
                  type="radio" value={value} />
                <span>{label}</span>
              </label>
            ))}
          </fieldset>
        </header>
        <div aria-live="polite" className={styles.srOnly} role="status">
          {overview.isFetching ? "Загружаем тренды за выбранный период." : data && !overview.isError ? "Тренды обновлены." : ""}
        </div>
        {overview.isError && <div className={styles.error}>
          <p role="alert">Не удалось {data ? "обновить" : "загрузить"} тренды.</p>
          <button onClick={() => void overview.refetch()} type="button">Повторить</button>
        </div>}
        {(!overview.isError || data) && (
          <div aria-busy={overview.isFetching} className={styles.lanes}>
            <TrendingLane id="trend-videos" title="Видео в тренде" icon={Clapperboard} section={data?.videos}
              loading={loading} skeleton={<div className={styles.videoGrid}>{Array.from({ length: 4 }, (_, index) =>
                <DiscoveryVideoCardSkeleton key={index} />)}</div>}>
              <ul className={styles.videoGrid}>
                {data?.videos.items.map((row) => row.video && <li key={row.entityId}>
                  <DiscoveryVideoWithPreview video={row.video} />
                  <TrendingViewChange views={row.currentViews} previousViews={row.previousViews} />
                </li>)}
              </ul>
            </TrendingLane>
            <TrendingLane id="trend-shorts" title="Shorts в тренде" icon={Zap} section={data?.shorts}
              loading={loading} skeleton={<div className={styles.shortsGrid}>{Array.from({ length: 7 }, (_, index) =>
                <ShortCardSkeleton key={index} />)}</div>}>
              <ul className={styles.shortsGrid}>
                {data?.shorts.items.map((row) => row.video && <li key={row.entityId}><ShortWithPreview video={row.video} /></li>)}
              </ul>
            </TrendingLane>
            <TrendingLane id="trend-authors" title="Авторы на подъёме" icon={UsersRound} section={data?.authors}
              loading={loading} skeleton={<div className={styles.authorGrid}>{Array.from({ length: 4 }, (_, index) =>
                <Skeleton className={styles.authorSkeleton} key={index} />)}</div>}>
              <ul className={styles.authorGrid}>
                {data?.authors.items.map((row) => row.channel && <li key={row.entityId}>
                  <TrendingAuthorCard channel={row.channel} netSubscribers={row.netSubscribers} />
                </li>)}
              </ul>
            </TrendingLane>
            <TrendingLane id="trend-categories" title="Растущие категории" icon={Layers3} section={data?.categories}
              loading={loading} skeleton={<div className={styles.categoryGrid}>{Array.from({ length: 4 }, (_, index) =>
                <Skeleton className={styles.categorySkeleton} key={index} />)}</div>}>
              <ul className={styles.categoryGrid}>
                {data?.categories.items.map((row) => row.category && <li key={row.entityId}>
                  <TrendingCategoryCard category={row.category} />
                </li>)}
              </ul>
            </TrendingLane>
          </div>
        )}
      </div>
    </div>
  );
}
