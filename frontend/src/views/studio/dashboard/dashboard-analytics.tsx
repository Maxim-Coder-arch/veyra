"use client";

import { useQuery } from "@tanstack/react-query";
import { Clock3, Eye, MessageSquare, Users } from "lucide-react";
import { useState } from "react";

import { studioAnalyticsOptions, type AnalyticsMetric, type AnalyticsPeriod } from "@/entities/studio/analytics";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { comparison, metricValue, percentage, timestamp } from "@/entities/studio/analytics-format";
import { AnalyticsChart } from "@/widgets/studio-analytics-chart";
import styles from "./dashboard.module.scss";

const periods: { value: AnalyticsPeriod; label: string }[] = [
  { value: "7", label: "Последние 7 дней" },
  { value: "28", label: "Последние 28 дней" },
  { value: "90", label: "Последние 90 дней" },
  { value: "365", label: "Последние 365 дней" },
  { value: "all", label: "За всё время" },
];

const metrics = [
  { key: "views", label: "Просмотры", icon: Eye },
  { key: "watchSeconds", label: "Время просмотра", icon: Clock3 },
  { key: "subscribers", label: "Прирост подписчиков", icon: Users },
  { key: "comments", label: "Комментарии", icon: MessageSquare },
] as const;

export function DashboardAnalytics({ userId }: { userId: string }) {
  const [period, setPeriod] = useState<AnalyticsPeriod>("28");
  const [metric, setMetric] = useState<AnalyticsMetric>("views");
  const query = useQuery(studioAnalyticsOptions(userId, period));
  const data = query.data;

  return (
    <section aria-label="Аналитика канала" className={styles.panel}>
      <header className={styles.sectionHeader}>
        <div><h2>Аналитика канала</h2><p>Квалифицированные просмотры и связанное время просмотра. Даты в UTC.</p></div>
        <select aria-label="Период аналитики" value={period} onChange={(event) => {
          const selected = periods.find((item) => item.value === event.target.value);
          if (selected) setPeriod(selected.value);
        }}>
          {periods.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
        </select>
      </header>
      {query.isPending ? <WorkspaceLoading label="Загрузка аналитики" rows={2} /> : !data ? (
        <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <div className={styles.metrics} role="group" aria-label="Показатель графика">
            {metrics.map(({ key, label, icon: Icon }) => {
              const change = comparison(data.current[key], data.previous?.[key]);
              return (
                <button aria-pressed={metric === key} className={styles.metric} key={key} type="button" onClick={() => setMetric(key)}>
                  <span><Icon aria-hidden="true" /> {label}</span>
                  <strong>{metricValue(key, data.current[key])}</strong>
                  {change && <small data-direction={Math.sign(change.difference)}>
                    {metricValue(key, change.difference, true)} · {change.percent === null ? "процент недоступен" : percentage.format(change.percent)}
                  </small>}
                  {data.previous && <small>Пред. период: {metricValue(key, data.previous[key])}</small>}
                  {key === "subscribers" && <small>Всего подписчиков: {metricValue(key, data.subscriberCount)}</small>}
                </button>
              );
            })}
          </div>
          {period === "all" && <p className={styles.note}>У периода «За всё время» нет предыдущего интервала той же длины.</p>}
          {metric === "subscribers" && <p className={styles.note}>{data.subscriptionHistoryFrom
            ? `Подтверждённая история событий с ${timestamp.format(new Date(data.subscriptionHistoryFrom))} UTC. Для неполных интервалов прирост не сравнивается.`
            : "История событий подписки пока недоступна."}</p>}
          <AnalyticsChart key={`${period}:${metric}`} format={(value) => metricValue(metric, value)}
            points={data.points.map((point) => ({ ...point, current: point.current[metric], previous: point.previous?.[metric] ?? null }))} />
        </>
      )}
    </section>
  );
}
