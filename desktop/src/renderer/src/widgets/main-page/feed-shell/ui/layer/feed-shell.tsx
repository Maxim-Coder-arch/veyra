import type { PropsWithChildren } from "react";

import styles from "../styles/feed-shell.module.scss";

export const FeedShell = ({ children }: PropsWithChildren) => <div className={styles.shell}>{children}</div>;
