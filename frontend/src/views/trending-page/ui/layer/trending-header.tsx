"use client";

import { useSearchParams } from "next/navigation";

import {
  readTrendingPeriod, trendingPath, trendingPeriods, type TrendingPeriod, type TrendingType,
} from "@/shared/config/navigation/trending";

import styles from "../styles/trending-page.module.scss";

export function useTrendingPeriod(type?: TrendingType) {
  const params = useSearchParams();
  const period = readTrendingPeriod(params.get("period"));

  function setPeriod(value: TrendingPeriod) {
    if (value !== period) window.history.pushState(null, "", trendingPath(type, value));
  }

  return { period, setPeriod };
}

export function TrendingHeader({ title, description, period, setPeriod }: {
  title: string;
  description?: string;
  period: TrendingPeriod;
  setPeriod: (period: TrendingPeriod) => void;
}) {
  return (
    <header className={styles.header}>
      <div>
        <h1>{title}</h1>
        {description && <p>{description}</p>}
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
  );
}
