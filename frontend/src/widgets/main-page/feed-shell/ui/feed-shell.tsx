"use client";

import { useEffect, useState, type PropsWithChildren } from "react";
import { feedThemes, useThemeStore } from "@/shared/model/appearance";
import { FeedNavigation } from "../../../app-navigation";
import styles from "./feed-shell.module.scss";

const atmosphereLayers = Object.keys(feedThemes);

export function FeedShell({ children }: PropsWithChildren) {
  const theme = useThemeStore((state) => state.theme);
  const [expanded, setExpanded] = useState(true);

  useEffect(() => {
    if (!useThemeStore.persist.hasHydrated()) void useThemeStore.persist.rehydrate();
  }, []);

  return (
    <div className={styles.shell} data-theme={theme}>
      <div className={styles.atmospheres} aria-hidden="true">
        {atmosphereLayers.map((layer) => <div className={styles[layer]} key={layer} />)}
      </div>
      <div className={styles.floor} aria-hidden="true">
        {atmosphereLayers.map((layer) => <div className={styles[layer]} key={layer} />)}
      </div>
      <a className={styles.skipLink} href="#feed">К содержимому</a>
      <div className={styles.frame} data-expanded={expanded}>
        <div className={styles.rail}>
          <div className={styles.railDecor} aria-hidden="true" />
          <FeedNavigation expanded={expanded} onExpandedChange={setExpanded} />
        </div>
        <main className={styles.feed} id="feed" tabIndex={-1}>{children}</main>
      </div>
    </div>
  );
}
