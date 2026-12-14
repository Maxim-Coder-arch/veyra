import type { ComponentProps } from "react";

import styles from "../styles/app-header.module.scss";

export function AppHeader({ className, children, ...props }: ComponentProps<"header">) {
  return (
    <header className={className ? `${styles.header} ${className}` : styles.header} {...props}>
      {children}
    </header>
  );
}
