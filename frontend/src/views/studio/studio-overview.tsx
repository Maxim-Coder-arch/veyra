"use client";

import { BarChart3, Clapperboard, CloudUpload, MessageSquare } from "lucide-react";
import Link from "next/link";

import { useCurrentUser } from "@/shared/model/auth";

import { DashboardAnalytics } from "./dashboard/dashboard-analytics";
import { DashboardComments } from "./dashboard/dashboard-comments";
import { DashboardContent } from "./dashboard/dashboard-content";
import styles from "./dashboard/dashboard.module.scss";

export function StudioOverview() {
  const userId = useCurrentUser().data?.id ?? "";

  return (
    <div className={styles.page}>
      <header className={styles.hero}>
        <div><h1>Панель управления</h1><p>Аналитика, публикации и активность вашего канала.</p></div>
        <div className={styles.quickActions}>
          <Link className={styles.primary} href="/studio/content/upload"><CloudUpload aria-hidden="true" /> Загрузить видео</Link>
          <Link href="/studio/content"><Clapperboard aria-hidden="true" /> Контент</Link>
          <Link href="/studio/analytics"><BarChart3 aria-hidden="true" /> Аналитика</Link>
          <Link href="/studio/comments"><MessageSquare aria-hidden="true" /> Комментарии</Link>
        </div>
      </header>
      <DashboardAnalytics userId={userId} />
      <DashboardContent userId={userId} />
      <DashboardComments userId={userId} />
    </div>
  );
}
