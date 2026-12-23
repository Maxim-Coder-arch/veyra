"use client";

import { useQuery } from "@tanstack/react-query";
import { useState } from "react";

import { studioAnalyticsOptions, type AnalyticsMetric, type AnalyticsPeriod } from "@/entities/studio/analytics";
import { metricValue, timestamp } from "@/entities/studio/analytics-format";
import { reachAnalyticsOptions } from "@/entities/studio/analytics-workspace";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";
import { AnalyticsChart } from "@/widgets/studio-analytics-chart";

import { AnalyticsDates, MetricCard } from "./metrics";
import styles from "./analytics.module.scss";

const metrics = [
  { key: "views", label: "Просмотры" },
  { key: "watchSeconds", label: "Время просмотра" },
  { key: "subscribers", label: "Чистый прирост подписчиков" },
  { key: "comments", label: "Комментарии" },
] as const;

export function ChannelOverview({ userId, period }: { userId: string; period: AnalyticsPeriod }) {
  const [metric, setMetric] = useState<AnalyticsMetric>("views");
  const query = useQuery(studioAnalyticsOptions(userId, period));
  const data = query.data;

  return (
    <>
      <section aria-label="Динамика канала" className={styles.panel}>
        <header className={styles.panelHeading}>
          <div><h2>Динамика канала</h2><p>Квалифицированные просмотры и накопленное по ним время.</p></div>
          {data && <AnalyticsDates range={data} />}
        </header>
        {query.isPending ? <WorkspaceLoading label="Загрузка динамики канала" /> : !data ? (
          <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            <div className={styles.metricGrid} role="group" aria-label="Метрика графика">
              {metrics.map(({ key, label }) => <MetricCard key={key} label={label} metric={key} onSelect={() => setMetric(key)}
                previous={data.previous?.[key]} selected={key === metric} value={data.current[key]}
                note={key === "subscribers" && data.current[key] === null ? "История периода неполная" : undefined} />)}
            </div>
            {query.isError && <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />}
            {metric === "subscribers" && data.subscriptionHistoryFrom &&
              <p className={styles.note}>События подписки подтверждены с {timestamp.format(new Date(data.subscriptionHistoryFrom))} UTC.</p>}
            {period === "all" && <p className={styles.note}>Для всего времени предыдущий период отсутствует.</p>}
            <AnalyticsChart key={`${period}:${metric}`} format={(value) => metricValue(metric, value)}
              points={data.points.map((point) => ({ ...point, current: point.current[metric], previous: point.previous?.[metric] ?? null }))}
              unavailable="За выбранный период нет данных для графика." />
          </>
        )}
      </section>
      <FeedReach period={period} userId={userId} />
    </>
  );
}

function FeedReach({ userId, period }: { userId: string; period: AnalyticsPeriod }) {
  const query = useQuery(reachAnalyticsOptions(userId, period));
  const data = query.data;
  return (
    <section aria-label="Охват в отслеживаемых лентах" className={styles.panel}>
      <header className={styles.panelHeading}>
        <div>
          <h2>Охват в отслеживаемых лентах</h2>
          <p>CTR — доля зарегистрированных показов, по которым произошёл переход до конца периода.</p>
        </div>
        {data && <AnalyticsDates range={data} />}
      </header>
      {query.isPending ? <WorkspaceLoading label="Загрузка показов" rows={2} /> : !data ? (
        <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
      ) : !data.current ? <p className={styles.empty}>Показы канала пока не зарегистрированы.</p> : (
        <>
          <div className={styles.metricGrid}>
            <MetricCard label="Показы" metric="impressions" previous={data.previous?.impressions} value={data.current.impressions} />
            <MetricCard label="Переходы по показам" metric="clicks" previous={data.previous?.clicks} value={data.current.clicks} />
            <MetricCard label="CTR показов" metric="rate" previous={data.previous?.clickThroughRate} value={data.current.clickThroughRate} />
          </div>
          {data.historyFrom && Date.parse(data.historyFrom) > Date.parse(data.from) && (
            <p className={styles.note}>Первый зарегистрированный показ — {timestamp.format(new Date(data.historyFrom))} UTC. Значения охватывают записанную часть периода.</p>
          )}
          {query.isError && <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />}
        </>
      )}
    </section>
  );
}
