import type { PropsWithChildren } from "react";

import type { FeedLayoutProps } from "../../../model/types";

import { FeedNavigation } from "@/widgets/app-navigation";

import styles from "../../styles/feed-shell.module.scss";

export function FeedLayout({
  children,
  expanded,
  onExpandedChange,
}: PropsWithChildren<FeedLayoutProps>) {
  return (
    <div className={styles.frame} data-expanded={expanded}>
      <div className={styles.rail}>
        <div className={styles.railDecor} aria-hidden="true" />

        <FeedNavigation
          expanded={expanded}
          onExpandedChange={onExpandedChange}
        />
      </div>

      <main className={styles.feed} id="feed" tabIndex={-1}>
        {children}
      </main>
    </div>
  );
}