"use client";

import { motion } from "framer-motion";
import Link from "next/link";
import { usePathname } from "next/navigation";
import type { ReactNode } from "react";

import { useAppReducedMotion } from "@/shared/model/appearance";
import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import { settingsOverview, settingsSections } from "../sections";
import styles from "./settings.module.scss";

export function SettingsLayout({ children }: { children: ReactNode }) {
  const { data: user, isPending } = useCurrentUser();
  const pathname = usePathname();
  const reducedMotion = useAppReducedMotion();
  const active = settingsSections.find((section) => section.href === pathname) ?? settingsOverview;

  return (
    <div className={styles.page}>
      <header className={styles.heading}>
        <h1>Настройки</h1>
        {user && <Link className={styles.identity} href="/profile">@{user.username}</Link>}
      </header>

      {isPending ? <WorkspaceLoading label="Загрузка настроек" /> : user ? (
        <div className={styles.layout}>
          <nav aria-label="Разделы настроек" className={styles.navigation}>
            {[settingsOverview, ...settingsSections].map(({ href, label, icon: Icon }) => (
              <Link aria-current={href === active.href ? "page" : undefined} className={styles.navLink} href={href} key={href}>
                <Icon aria-hidden="true" />
                <span>{label}</span>
              </Link>
            ))}
          </nav>

          <motion.section
            animate={{ opacity: 1, y: 0 }}
            aria-labelledby="settings-section-title"
            className={styles.content}
            initial={reducedMotion ? false : { opacity: 0, y: motionOffset.sm }}
            key={active.id}
            transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.out }}
          >
            <header className={styles.sectionHeading}>
              <h2 id="settings-section-title">{active.label}</h2>
              <p>{active.description}</p>
            </header>
            {children}
          </motion.section>
        </div>
      ) : (
        <section className={workspace.panel}>
          <h2>Войдите в аккаунт</h2>
          <p className={workspace.muted}>Настройки доступны после входа в Veyra.</p>
          <div className={workspace.actions}>
            <Link className={workspace.primary} href="/auth/login">Войти</Link>
          </div>
        </section>
      )}
    </div>
  );
}
