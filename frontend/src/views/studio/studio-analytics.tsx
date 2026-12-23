"use client";

import { useCurrentUser } from "@/shared/model/auth";

import { DashboardAnalytics } from "./dashboard/dashboard-analytics";
import styles from "./dashboard/dashboard.module.scss";

export function StudioAnalyticsPage() {
  const userId = useCurrentUser().data?.id ?? "";
  return (
    <div className={styles.page}>
      <h1>Аналитика</h1>
      <DashboardAnalytics userId={userId} />
    </div>
  );
}
