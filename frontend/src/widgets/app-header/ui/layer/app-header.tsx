import type { ComponentProps, ReactNode } from "react";

import { HeaderSearch } from "./components/header-search";
import { HeaderActions } from "./components/header-actions";

import styles from "../styles/app-header.module.scss";

type AppHeaderProps = ComponentProps<"header"> & {
  leading: ReactNode;
  showSearch?: boolean;
  watch?: boolean;
};

export const AppHeader = ({
  className,
  leading,
  showSearch = true,
  watch = false,
  ...props
}: AppHeaderProps) => (
  <header
    className={className ? `${styles["header"]} ${className}` : styles["header"]}
    data-watch={watch || undefined}
    {...props}
  >
    <div className={styles.headerLeading}>{leading}</div>
    <div className={styles.headerContent}>
      {showSearch && <HeaderSearch />}
      <HeaderActions />
    </div>
  </header>
);
