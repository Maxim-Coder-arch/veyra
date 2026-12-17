import { Link } from "@/shared/ui/link";

import { House } from "lucide-react";

import styles from "../../styles/app-header.module.scss";

export const HeaderHome = () => (
  <div className={styles.home}>
    <Link aria-label="Главная" href="/">
      <House aria-hidden="true" />
    </Link>
  </div>
);