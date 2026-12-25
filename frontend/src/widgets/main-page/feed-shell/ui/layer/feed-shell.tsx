import type { PropsWithChildren } from "react";

import styles from "../styles/feed-shell.module.scss";

export function FeedShell({ children }: PropsWithChildren) {
  return <div className={styles.shell}>{children}</div>;
}
