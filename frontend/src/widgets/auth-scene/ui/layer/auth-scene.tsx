"use client";

import { LayoutGroup, MotionConfig } from "framer-motion";
import { ArrowUpRight, AudioLines } from "lucide-react";
import Link from "next/link";
import type { PropsWithChildren } from "react";

import { AuthArtwork } from "./components/auth-artwork";
import { AuthModeNavigation } from "./components/auth-mode-navigation";

import styles from "../styles/auth-scene.module.scss";

export function AuthScene({ children }: PropsWithChildren) {
  return (
    <MotionConfig reducedMotion="user">
      <LayoutGroup id="auth-scene">
        <div className={styles.scene}>
          <div className={styles.topbar}>
            <Link aria-label="Veyra — главная" className={styles.brand} href="/">
              <span className={styles.brandIcon}><AudioLines aria-hidden="true" /></span>
              Veyra
            </Link>
            <Link className={styles.back} href="/">
              На главную <ArrowUpRight aria-hidden="true" />
            </Link>
          </div>
          <AuthArtwork />
          <div className={styles.workspace}>
            <div className={styles.inner}>
              <AuthModeNavigation />
              {children}
            </div>
          </div>
        </div>
      </LayoutGroup>
    </MotionConfig>
  );
}
