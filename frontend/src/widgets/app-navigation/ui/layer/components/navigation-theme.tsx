import { ThemeSelect } from "@/features/user-settings/theme-select";

import styles from "../../styles/feed-navigation.module.scss";

export function NavigationTheme({ expanded }: { expanded: boolean }) {
  return (
    <div className={styles.theme}>
      <ThemeSelect compact={!expanded} errorClassName={styles.themeError} />
    </div>
  );
}
