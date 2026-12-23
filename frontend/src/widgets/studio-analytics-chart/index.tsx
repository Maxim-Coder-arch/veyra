"use client";

import { useState } from "react";

import { date } from "@/entities/studio/analytics-format";

import styles from "./studio-analytics-chart.module.scss";

export interface ChartPoint {
  from: string;
  until: string;
  previousFrom: string | null;
  previousUntil: string | null;
  current: number | null;
  previous: number | null;
}

const WIDTH = 800;
const HEIGHT = 192;
const INSET = 12;

function path(values: (number | null)[], x: (index: number) => number, y: (value: number) => number) {
  return values.map((value, index) => value === null ? "" :
    `${index === 0 || values[index - 1] === null ? "M" : "L"} ${x(index)} ${y(value)}`).join(" ");
}

function pointDate(from: string, until: string) {
  const end = Math.max(Date.parse(from), Date.parse(until) - 1);
  const first = date.format(new Date(from));
  const last = date.format(new Date(end));
  return first === last ? first : `${first} – ${last}`;
}

export function AnalyticsChart({ points, format, unavailable = "Данных для графика пока нет." }: {
  points: readonly ChartPoint[];
  format: (value: number | null) => string;
  unavailable?: string;
}) {
  const [selected, setSelected] = useState(points.length - 1);
  const index = Math.max(0, Math.min(points.length - 1, selected));
  const point = points[index];
  const current = points.map((item) => item.current);
  const previous = points.map((item) => item.previous);
  const values = [...current, ...previous].filter((value): value is number => value !== null);
  if (!point || !values.length) return <p className={styles.empty}>{unavailable}</p>;

  const min = Math.min(0, ...values);
  const max = Math.max(min + 1, ...values);
  const x = (n: number) => points.length === 1 ? WIDTH / 2 : INSET + n * (WIDTH - 2 * INSET) / (points.length - 1);
  const y = (value: number) => HEIGHT - INSET - (value - min) * (HEIGHT - 2 * INSET) / (max - min);
  const ticks = Array.from({ length: 4 }, (_, n) => max - n * (max - min) / 3);
  const past = point.previousFrom && point.previousUntil
    ? pointDate(point.previousFrom, point.previousUntil) : null;

  return (
    <div className={styles.chart}>
      <div aria-label="Значения выбранного интервала" className={styles.legend} role="status">
        <span><i /> Текущий · {pointDate(point.from, point.until)} · <b>{format(point.current)}</b></span>
        {past && <span><i /> Предыдущий · {past} · <b>{format(point.previous)}</b></span>}
      </div>
      <div className={styles.chartGrid}>
        <div className={styles.axis} aria-hidden="true">
          {ticks.map((value) => <span key={value}>{format(value)}</span>)}
        </div>
        <svg aria-hidden="true" className={styles.plot} preserveAspectRatio="none" viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
          onPointerMove={(event) => {
            const box = event.currentTarget.getBoundingClientRect();
            const relative = (event.clientX - box.left) * WIDTH / box.width;
            setSelected(Math.round((relative - INSET) * (points.length - 1) / (WIDTH - 2 * INSET)));
          }}>
          {ticks.map((value) => <line className={styles.guide} key={value} x1={0} x2={WIDTH} y1={y(value)} y2={y(value)} />)}
          <path className={styles.previousLine} d={path(previous, x, y)} />
          <path className={styles.currentLine} d={path(current, x, y)} />
          {[current, previous].map((series, seriesIndex) =>
            series.map((value, n) => value !== null && n !== index && series[n - 1] == null && series[n + 1] == null
              ? <circle className={seriesIndex === 0 ? styles.chartDot : styles.previousDot}
                key={`${seriesIndex}:${n}`} cx={x(n)} cy={y(value)} r={3} />
              : null))}
          <line className={styles.cursor} x1={x(index)} x2={x(index)} y1={0} y2={HEIGHT} />
          {current[index] != null && <circle className={styles.chartDot} cx={x(index)} cy={y(current[index])} r={4} />}
          {previous[index] != null && <circle className={styles.previousDot} cx={x(index)} cy={y(previous[index])} r={4} />}
        </svg>
      </div>
      <div className={styles.chartDates} aria-hidden="true"><span>{date.format(new Date(points[0].from))}</span><span>{date.format(Date.parse(points[points.length - 1].until) - 1)}</span></div>
      <label className={styles.scrubber}>
        <span>Интервал графика</span>
        <input aria-valuetext={pointDate(point.from, point.until)} min={0} max={points.length - 1} type="range"
          value={index} disabled={points.length === 1} onChange={(event) => setSelected(event.target.valueAsNumber)} />
      </label>
    </div>
  );
}
