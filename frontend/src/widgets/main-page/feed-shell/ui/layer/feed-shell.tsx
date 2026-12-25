import type { PropsWithChildren } from "react";

import styles from "../styles/feed-shell.module.scss";

export function FeedShell({ children, lightPalette }: PropsWithChildren<{ lightPalette?: boolean }>) {
  return <div className={styles.shell} data-light-palette={lightPalette || undefined}>{children}</div>;
}
