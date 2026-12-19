import type { ComponentProps } from "react";

import { HeaderHome } from "./components/header-home";
import { HeaderSearch } from "./components/header-search";
import { HeaderActions } from "./components/header-actions";

import styles from "../styles/app-header.module.scss";

type AppHeaderProps = ComponentProps<"header"> & {
  showSearch?: boolean;
  watch?: boolean;
};

export const AppHeader = ({
  className,
  showSearch = true,
  watch = false,
  ...props
}: AppHeaderProps) => (
  <header
    className={className ? `${styles["header"]} ${className}` : styles["header"]}
    data-watch={watch || undefined}
    {...props}
  >
    <HeaderHome watch={watch} />

    {showSearch && <HeaderSearch />}

    <HeaderActions />
  </header>
);
