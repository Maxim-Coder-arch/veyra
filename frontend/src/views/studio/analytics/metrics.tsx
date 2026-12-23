import type { ReactNode } from "react";

import { comparison, metricValue, percentage } from "@/entities/studio/analytics-format";
import type { AnalyticsRange } from "@/entities/studio/analytics-workspace";

import styles from "./analytics.module.scss";

const calendar = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });
const points = new Intl.NumberFormat("ru", { maximumFractionDigits: 2, signDisplay: "exceptZero" });

export function analyticsRangeLabel(from: string, until: string) {
  const end = Math.max(Date.parse(from), Date.parse(until) - 1);
  return `${calendar.format(new Date(from))} — ${calendar.format(end)}`;
}

export function AnalyticsDates({ range }: { range: AnalyticsRange }) {
  return (
    <div className={styles.dates}>
      <strong>{analyticsRangeLabel(range.from, range.until)} · UTC</strong>
      {range.previousFrom && range.previousUntil && <span>Сравнение с {analyticsRangeLabel(range.previousFrom, range.previousUntil)}</span>}
    </div>
  );
}

function formatMetric(metric: string, value: number | null) {
  if (value === null) return "—";
  if (metric === "rate") return percentage.format(value).replace(/^\+/, "");
  if (metric === "averageWatchSeconds") return `${new Intl.NumberFormat("ru", { maximumFractionDigits: 1 }).format(value)} с`;
  return metricValue(metric, value);
}

export function MetricDelta({ metric, current, previous }: { metric: string; current: number | null; previous?: number | null }) {
  const delta = comparison(current, previous);
  if (!delta) return null;
  const difference = metric === "rate" ? `${points.format(delta.difference * 100)} п. п.`
    : metric === "averageWatchSeconds" ? `${points.format(delta.difference)} с`
      : metricValue(metric, delta.difference, true);
  return <small className={styles.delta}>
    {difference}{metric !== "rate" && delta.percent !== null && ` · ${percentage.format(delta.percent)}`}
  </small>;
}

export function MetricCard({ label, metric, value, previous, selected, onSelect, note }: {
  label: string;
  metric: string;
  value: number | null;
  previous?: number | null;
  selected?: boolean;
  onSelect?: () => void;
  note?: ReactNode;
}) {
  const content = <>
    <span>{label}</span>
    <strong>{formatMetric(metric, value)}</strong>
    <MetricDelta current={value} metric={metric} previous={previous} />
    {previous !== undefined && <small>Пред. период: {formatMetric(metric, previous)}</small>}
    {note && <small>{note}</small>}
  </>;
  return onSelect ? (
    <button aria-pressed={selected} className={styles.metric} onClick={onSelect} type="button">{content}</button>
  ) : <div className={styles.metric}>{content}</div>;
}

export { formatMetric };
