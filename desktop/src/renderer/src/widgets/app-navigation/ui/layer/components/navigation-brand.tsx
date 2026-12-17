import { AudioLines } from "lucide-react";

import { Link } from "@/shared/ui/link";

import type { NavigationBrandProps } from "../../../models/types";

import styles from "../../styles/feed-navigation.module.scss";

export function NavigationBrand({ onNavigate }: NavigationBrandProps) {
  return (
    <Link
      className={styles.brand}
      href="/"
      aria-label="Veyra — главная"
      onClick={() => onNavigate("home")}
    >
      <span className={styles.brandMark}>
        <AudioLines aria-hidden="true" />
      </span>

      <span className={styles.brandText} aria-hidden="true">
        Veyra
      </span>
    </Link>
  );
}