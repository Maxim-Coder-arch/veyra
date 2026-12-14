import Link from "next/link";

import styles from "../../styles/feed-shell.module.scss";

export function FeedSkipLink() {
  return (
    <Link className={styles.skipLink} href="#feed">
      К содержимому
    </Link>
  );
}