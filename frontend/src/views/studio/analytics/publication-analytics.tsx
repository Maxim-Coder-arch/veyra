"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, Pencil } from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { metricValue, timestamp } from "@/entities/studio/analytics-format";
import { publicationAnalyticsOptions } from "@/entities/studio/analytics-workspace";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";
import { AnalyticsChart } from "@/widgets/studio-analytics-chart";

import { PublicationThumbnail, publicationMetrics, publicationType } from "./content-analytics";
import { analyticsHref, type AnalyticsLocation } from "./location";
import { AnalyticsDates, MetricCard } from "./metrics";
import styles from "./analytics.module.scss";

export function PublicationAnalyticsPanel({ userId, location, videoId }: {
  userId: string;
  location: AnalyticsLocation;
  videoId: string;
}) {
  const [metric, setMetric] = useState<"views" | "watchSeconds">("views");
  const query = useQuery(publicationAnalyticsOptions(userId, location.period, videoId));
  const data = query.data;

  return (
    <section className={styles.panel} aria-label="Статистика публикации">
      <Link className={styles.actionLink} href={analyticsHref({ ...location, video: undefined })}>
        <ArrowLeft aria-hidden="true" /> К публикациям
      </Link>
      {query.isPending ? <WorkspaceLoading label="Загрузка статистики публикации" /> : !data ? (
        <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <header className={styles.panelHeading}>
            <div className={styles.publication}>
              <PublicationThumbnail publication={data.publication} userId={userId} />
              <div>
                <h2>{data.publication.title}</h2>
                <p>{publicationType[data.publication.contentType]} · {timestamp.format(new Date(data.publication.publishedAt))} UTC</p>
              </div>
            </div>
            <Link className={styles.actionLink} href={`/studio/content/${data.publication.id}`}>
              <Pencil aria-hidden="true" /> Редактировать
            </Link>
          </header>
          {data.points[0] && <AnalyticsDates range={{
            from: data.points[0].from,
            until: data.points.at(-1)!.until,
            previousFrom: data.points[0].previousFrom,
            previousUntil: data.points.at(-1)!.previousUntil,
          }} />}
          <div className={styles.metricGrid} role="group" aria-label="Показатели публикации">
            {publicationMetrics.map(({ key, label }) => {
              const chartMetric = key === "views" || key === "watchSeconds" ? key : null;
              return <MetricCard key={key} label={label} metric={key} value={data.publication.metrics[key]} previous={data.previous?.[key]}
                onSelect={chartMetric ? () => setMetric(chartMetric) : undefined} selected={key === metric} />;
            })}
          </div>
          {query.isError && <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />}
          <AnalyticsChart key={`${location.period}:${metric}`} format={(value) => metricValue(metric, value)}
            points={data.points.map((point) => ({ ...point, current: point.current?.[metric] ?? null, previous: point.previous?.[metric] ?? null }))}
            unavailable="В выбранном периоде нет данных для графика." />
          <p className={styles.note}>Средняя длительность — накопленное время, делённое на число квалифицированных просмотров.</p>
        </>
      )}
    </section>
  );
}
