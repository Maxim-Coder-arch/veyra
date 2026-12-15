"use client";

import type { PropsWithChildren } from "react";

import { useFeedShell } from "../../hooks/use-feed-shell";
import { FeedAtmosphere } from "./components/feed-atmosphere";

import styles from "../styles/feed-shell.module.scss";

export function FeedShell({ children }: PropsWithChildren) {
  const { theme } = useFeedShell();

  return (
    <div className={styles.shell} data-theme={theme}>
      <FeedAtmosphere />
      {children}
    </div>
  );
}
