import type { ComponentProps } from "react";

import { HeaderHome } from "./components/header-home";
import { HeaderSearch } from "./components/header-search";
import { HeaderActions } from "./components/header-actions";

import styles from "../styles/app-header.module.scss";

export const AppHeader = ({
  className,
  ...props
}: ComponentProps<"header">) => (
  <header
    className={className ? `${styles.header} ${className}` : styles.header}
    {...props}
  >
    <HeaderHome />

    <HeaderSearch />

    <HeaderActions />
  </header>
);