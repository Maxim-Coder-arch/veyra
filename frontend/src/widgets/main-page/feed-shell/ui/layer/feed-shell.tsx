"use client";

import type { PropsWithChildren } from "react";

import { useFeedShell } from "../../hooks/use-feed-shell";
import { FeedAtmosphere } from "./components/feed-atmosphere";

import styles from "../styles/feed-shell.module.scss";

export function FeedShell({ children, quiet = false }: PropsWithChildren<{ quiet?: boolean }>) {
  const { theme } = useFeedShell();

  return (
    <div className={styles.shell} data-theme={theme}>
      {!quiet && theme !== "graphite" && <FeedAtmosphere />}
      {children}
    </div>
  );
}
