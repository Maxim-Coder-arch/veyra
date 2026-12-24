"use client";

import { useQuery } from "@tanstack/react-query";
import { useState } from "react";

import type { AnalyticsPeriod } from "@/entities/studio/analytics";
import { metricValue, timestamp } from "@/entities/studio/analytics-format";
import { audienceAnalyticsOptions, type SubscriptionCounts } from "@/entities/studio/analytics-workspace";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";
import { AnalyticsChart } from "@/widgets/studio-analytics-chart";

import { AnalyticsDates, MetricCard } from "./metrics";
import styles from "./analytics.module.scss";

const metrics = [
  { key: "subscriptions", label: "Подписки" },
  { key: "unsubscriptions", label: "Отписки" },
  { key: "net", label: "Чистый прирост" },
] as const;

export function AudienceAnalyticsPanel({ userId, period }: { userId: string; period: AnalyticsPeriod }) {
  const [metric, setMetric] = useState<keyof SubscriptionCounts>("net");
  const query = useQuery(audienceAnalyticsOptions(userId, period));
  const data = query.data;

  return (
    <section aria-label="Динамика подписчиков" className={styles.panel}>
      <header className={styles.panelHeading}>
        <div><h2>Динамика подписчиков</h2><p>Чистый прирост равен подпискам за вычетом отписок.</p></div>
        {data && <AnalyticsDates range={data} />}
      </header>
      {query.isPending ? <WorkspaceLoading label="Загрузка аудитории" /> : !data ? (
        <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <div className={styles.metricGrid} role="group" aria-label="Событие на графике">
            <MetricCard label="Всего подписчиков" metric="total" note="Текущее число подписчиков канала" value={data.subscriberCount} />
            {metrics.map(({ key, label }) => <MetricCard label={label} metric={key} key={key} selected={key === metric}
              onSelect={() => setMetric(key)} previous={data.previous === null && data.previousFrom ? null : data.previous?.[key]}
              value={data.current?.[key] ?? null} />)}
          </div>
          {query.isError && <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />}
          <p className={styles.note}>{data.historyFrom
            ? `Подтверждённая история с ${timestamp.format(new Date(data.historyFrom))} UTC. Неполные интервалы отмечены пропусками.`
            : "История подписок и отписок пока недоступна."}</p>
          {period === "all" && <p className={styles.note}>Итоги охватывают записанную историю событий.</p>}
          <AnalyticsChart key={`${period}:${metric}`} format={(value) => metricValue(metric, value)}
            points={data.points.map((point) => ({ ...point, current: point.current?.[metric] ?? null, previous: point.previous?.[metric] ?? null }))}
            unavailable="В выбранном периоде нет интервалов с подтверждённой историей." />
        </>
      )}
    </section>
  );
}
