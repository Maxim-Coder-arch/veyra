"use client";

import type { PropsWithChildren } from "react";

import { FeedAtmosphere } from "./components/feed-atmosphere";
import { FeedSkipLink } from "./components/feed-skip-link";
import { FeedLayout } from "./components/feed-layout";

import { useFeedShell } from "../../hooks/use-feed-shell";

import styles from "../styles/feed-shell.module.scss";

export function FeedShell({ children }: PropsWithChildren) {
  const { theme, expanded, setExpanded } = useFeedShell();

  return (
    <div className={styles.shell} data-theme={theme}>
      <FeedAtmosphere />

      <FeedSkipLink />

      <FeedLayout
        expanded={expanded}
        onExpandedChange={setExpanded}
      >
        {children}
      </FeedLayout>
    </div>
  );
}
