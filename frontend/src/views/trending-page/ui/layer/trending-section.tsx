import { ArrowUpRight, type LucideIcon } from "lucide-react";
import Link from "next/link";
import type { ReactNode } from "react";

import type { TrendingSection } from "../../model/overview";
import styles from "../styles/trending-page.module.scss";

export function TrendingLane({ id, title, href, icon: Icon, section, loading, skeleton, children }: {
  id: string;
  title: string;
  href: string;
  icon: LucideIcon;
  section?: TrendingSection;
  loading: boolean;
  skeleton: ReactNode;
  children: ReactNode;
}) {
  return (
    <section aria-labelledby={id} className={styles.lane}>
      <div className={styles.laneHeader}>
        <h2 id={id}><Icon aria-hidden="true" />{title}</h2>
        <Link aria-label={`Смотреть все — ${title}`} className={styles.viewAll} href={href}>
          Смотреть все <ArrowUpRight aria-hidden="true" />
        </Link>
      </div>
      {loading ? skeleton : section?.status === "warming_up"
        ? <p className={styles.empty}>Данные для этого периода ещё собираются.</p>
        : section?.items.length
          ? children
          : <p className={styles.empty}>За этот период подборка пока пуста.</p>}
    </section>
  );
}
