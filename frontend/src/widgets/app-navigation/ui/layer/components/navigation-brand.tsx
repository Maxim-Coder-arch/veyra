"use client";

import { AudioLines } from "lucide-react";

import { NavigationLink } from "./navigation-link";

import styles from "../../styles/feed-navigation.module.scss";

export function NavigationBrand() {
  return (
    <NavigationLink
      className={styles.brand}
      href="/"
      aria-label="Veyra — главная"
    >
      <span className={styles.brandMark}>
        <AudioLines aria-hidden="true" />
      </span>

      <span className={styles.brandText} aria-hidden="true">
        Veyra
      </span>
    </NavigationLink>
  );
}