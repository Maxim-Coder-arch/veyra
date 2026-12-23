"use client";

import { CalendarDays } from "lucide-react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";

import { analyticsPeriods } from "@/entities/studio/analytics";
import { useCurrentUser } from "@/shared/model/auth";

import { AudienceAnalyticsPanel } from "./analytics/audience-analytics";
import { ChannelOverview } from "./analytics/channel-overview";
import { ContentAnalyticsPanel } from "./analytics/content-analytics";
import { analyticsHref, analyticsTabs, readAnalyticsLocation, type AnalyticsLocation } from "./analytics/location";
import { PublicationAnalyticsPanel } from "./analytics/publication-analytics";
import styles from "./analytics/analytics.module.scss";

export function StudioAnalyticsPage() {
  const params = useSearchParams();
  const userId = useCurrentUser().data?.id ?? "";
  const location = readAnalyticsLocation(params);

  function update(changes: Partial<AnalyticsLocation>) {
    const href = analyticsHref({ ...location, ...changes });
    if (href !== analyticsHref(location)) window.history.pushState(null, "", href);
  }

  return (
    <div className={styles.page}>
      <header className={styles.hero}>
        <h1>Аналитика</h1>
        <label className={styles.period}>
          <CalendarDays aria-hidden="true" />
          <select aria-label="Период аналитики" value={location.period} onChange={(event) => {
            const period = analyticsPeriods.find(({ value }) => value === event.target.value)?.value;
            if (period) update({ period, page: 1 });
          }}>
            {analyticsPeriods.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
      </header>
      <nav aria-label="Разделы аналитики" className={styles.navigation}>
        {analyticsTabs.map(({ value, label }) => (
          <Link aria-current={location.tab === value ? "page" : undefined} key={value}
            href={analyticsHref({ ...location, tab: value, video: undefined })}>{label}</Link>
        ))}
      </nav>
      {location.tab === "overview" && <ChannelOverview userId={userId} period={location.period} />}
      {location.tab === "content" && (location.video
        ? <PublicationAnalyticsPanel key={location.video} userId={userId} location={location} videoId={location.video} />
        : <ContentAnalyticsPanel userId={userId} location={location} onChange={update} />)}
      {location.tab === "audience" && <AudienceAnalyticsPanel userId={userId} period={location.period} />}
    </div>
  );
}
